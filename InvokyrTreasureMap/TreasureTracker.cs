using System;
using System.Collections.Generic;
using _200_Dev.Entities;
using _200_Dev.Entities.Monsters.WanderingDice;
using Entities.Monster;
using Entities.Player;
using Il2CppInterop.Runtime;
using InvokyrRoomMap;
using Items;
using UnityEngine;

namespace InvokyrTreasureMap;

/// <summary>
/// Treasure pings (addon for Invokyr Room Map). Treasure is only put on the map once someone has actually seen it: it must be in
/// your camera view (or in front of a teammate), within sight distance, with nothing solid in between.
/// The marker then stays at the spot it was last seen, so you can find things you left behind.
///
/// Tracked: treasure dice (WanderingDiceEntity), loose items whose class is listed in
/// TreasureItemTypes, and unopened dice boxes. A marker goes away when the treasure is picked up,
/// the box is opened, the object is destroyed, or someone looks at the remembered spot and it is gone.
/// </summary>
internal sealed class TreasureTracker
{
    private enum Kind { Dice, Item, Box }

    private sealed class Spot
    {
        public Kind Kind;
        public Component Obj;          // the entity / item / box
        public Transform Root;
        public Collider Col;           // used for the sight target point, may be null
        public string TypeName;
        public bool Present;           // still exists and is still treasure
        public bool Known;             // seen at least once and not proven gone
        public bool SeenNow;
        public Vector3 LastSeen;
        public float FoundAt = -999f;  // time of the most recent "find" (drives the ping animation)
        public readonly MapMarker Marker = new() { Layer = MarkerLayer.BelowUnits };
    }

    private const float PingSeconds = 1.6f;
    private static readonly Color Gold = new(1f, 0.80f, 0.22f);
    private static readonly Color ConeColor = new(0.30f, 0.80f, 0.90f);

    private readonly Dictionary<IntPtr, Spot> _spots = new();
    private readonly HashSet<string> _loggedTypes = new();
    private readonly Dictionary<string, bool> _typeIsTreasure = new();
    private readonly List<IntPtr> _remove = new();
    private readonly List<Viewer> _viewers = new();
    private float _nextRefresh, _nextSight, _nextDebug;

    private readonly MapMarker _cone = new()
    {
        Pivot = new Vector2(0.5f, 0f), Rotate = true, Color = ConeColor, Layer = MarkerLayer.BelowUnits,
    };
    internal int KnownCount { get; private set; }

    private struct Viewer
    {
        public Vector3 Eye;
        public Vector3 Forward;
        public Transform Root;     // the viewer's own colliders never block their sight
        public Camera Cam;         // set for you: exact view frustum; null for teammates: flat cone
    }

    internal void Clear()
    {
        _spots.Clear();
        KnownCount = 0;
    }

    internal void Update(PlayerEntity me, IReadOnlyCollection<PlayerEntity> mates)
    {
        if (!Cfg.Enabled.Value) return;

        float now = Time.time;
        if (now >= _nextRefresh) { _nextRefresh = now + 1f; Refresh(); }
        if (now >= _nextSight) { _nextSight = now + 0.15f; Look(me, mates, now); }

        int known = 0;
        foreach (var s in _spots.Values) if (s.Present && s.Known) known++;
        KnownCount = known;

        if (Cfg.DebugLog.Value && now >= _nextDebug)
        {
            _nextDebug = now + 3f;
            int present = 0;
            foreach (var s in _spots.Values) if (s.Present) present++;
            Plugin.L.LogInfo($"[treasure] tracked={present} known={known} viewers={_viewers.Count}");
        }
    }

    /// <summary>Marker source for RoomMap: the view cone plus every remembered treasure.</summary>
    internal void Fill(List<MapMarker> into, Vector3 selfPos, float selfYaw, float coneAngle)
    {
        Sprites.Ensure();
        float now = Time.time;

        if (Cfg.ShowViewCone.Value)
        {
            float len = Mathf.Max(2f, Cfg.SightDistance.Value);
            _cone.Sprite = Sprites.Cone(coneAngle);
            _cone.Position = selfPos;
            _cone.Yaw = selfYaw;
            _cone.SizeMetres = new Vector2(len * 2f, len);
            into.Add(_cone);
        }

        if (!Cfg.Enabled.Value) return;
        foreach (var s in _spots.Values)
        {
            if (!s.Present || !s.Known) continue;
            float since = now - s.FoundAt;
            var m = s.Marker;
            m.Position = s.LastSeen;
            m.Sprite = s.Kind == Kind.Box ? Sprites.Box : Sprites.Die;
            m.SizePixels = new Vector2(13f, 13f);
            var c = Gold; c.a = s.SeenNow ? 1f : 0.8f;
            m.Color = c;
            m.Ping = since >= 0f && since < PingSeconds ? since / PingSeconds : -1f;
            m.EdgePointer = Cfg.EdgePointers.Value;
            into.Add(m);
        }
    }

    // ---------- finding candidates ----------

    private void Refresh()
    {
        foreach (var s in _spots.Values) s.Present = false;

        // treasure dice: monsters of type WanderingDiceEntity
        try
        {
            var em = EntityManager.Instance;
            var src = em != null ? em.MonsterEntities : null;
            if (src != null)
                for (int i = 0; i < src.Count; i++)
                {
                    MonsterEntity m = src[i];
                    if (!Alive(m)) continue;
                    var dice = m.TryCast<WanderingDiceEntity>();
                    if (dice == null) continue;
                    bool carried = false, gone = false;
                    try { carried = dice.grabber != null; } catch { }
                    try { gone = dice.isDespawned; } catch { }
                    if (carried || gone || !Active(dice)) continue;
                    Touch(dice, Kind.Dice, "WanderingDiceEntity");
                }
        }
        catch { }

        // loose items lying in the world
        if (!string.IsNullOrWhiteSpace(Cfg.ItemTypes.Value))
        {
            try
            {
                foreach (var item in UnityEngine.Object.FindObjectsOfType<Item>())
                {
                    if (!Alive(item) || !Active(item)) continue;
                    try { if (item.ItemOwner != null) continue; } catch { continue; }
                    try { if (item.GetComponentInParent<MonsterEntity>() != null) continue; } catch { } // the dice's own grab tool
                    string type = TypeName(item);
                    if (!IsTreasureType(item, type)) continue;
                    Touch(item, Kind.Item, type);
                }
            }
            catch { }
        }

        // unopened dice boxes
        if (Cfg.ShowDiceBoxes.Value)
        {
            try
            {
                foreach (var box in UnityEngine.Object.FindObjectsOfType<DiceBox>())
                {
                    if (!Alive(box) || !Active(box)) continue;
                    bool opened = false;
                    try { opened = box._alreadyInteractedWith; } catch { }
                    if (opened) continue;
                    Touch(box, Kind.Box, "DiceBox");
                }
            }
            catch { }
        }

        _remove.Clear();
        foreach (var kv in _spots) if (!kv.Value.Present) _remove.Add(kv.Key);
        foreach (var k in _remove) _spots.Remove(k);
    }

    private void Touch(Component obj, Kind kind, string type)
    {
        IntPtr key = obj.Pointer;
        if (!_spots.TryGetValue(key, out var s))
        {
            s = new Spot { Kind = kind, TypeName = type };
            _spots[key] = s;
            try { s.Root = obj.transform; } catch { return; }
            try { s.Col = obj.GetComponentInChildren<Collider>(); } catch { }
        }
        s.Obj = obj;
        s.Present = true;
    }

    /// <summary>Matches the item's class or any of its base classes against TreasureItemTypes.</summary>
    private bool IsTreasureType(Item item, string type)
    {
        string key = Cfg.ItemTypes.Value + "|" + type;
        if (_typeIsTreasure.TryGetValue(key, out bool yes)) return yes;

        yes = false;
        var chain = new List<string>();
        try
        {
            var t = item.GetIl2CppType();
            for (int depth = 0; t != null && depth < 12; depth++, t = t.BaseType)
            {
                chain.Add(t.Name);
                if (Cfg.IsTreasureItem(t.Name)) { yes = true; break; }
            }
        }
        catch { }
        _typeIsTreasure[key] = yes;

        if (_loggedTypes.Add(type))
        {
            string name = "";
            try { name = item.gameObject.name; } catch { }
            Plugin.L.LogInfo($"Item seen: {type} \"{name}\" ({string.Join(" > ", chain)}){(yes ? "  (treasure)" : "")}");
        }
        return yes;
    }

    // ---------- sight ----------

    private void Look(PlayerEntity me, IReadOnlyCollection<PlayerEntity> mates, float now)
    {
        _viewers.Clear();
        var cam = Camera.main;
        Transform meRoot = null;
        try { meRoot = me.transform; } catch { }
        if (cam != null)
            _viewers.Add(new Viewer { Eye = cam.transform.position, Forward = cam.transform.forward, Root = meRoot, Cam = cam });

        if (Cfg.FromTeammates.Value && mates != null)
        {
            foreach (var p in mates)
            {
                try
                {
                    var t = p.transform;
                    _viewers.Add(new Viewer { Eye = t.position + Vector3.up * 1.6f, Forward = t.forward, Root = t });
                }
                catch { }
            }
        }

        float maxDist = Mathf.Max(2f, Cfg.SightDistance.Value);
        foreach (var s in _spots.Values)
        {
            s.SeenNow = false;
            Vector3 target;
            try { target = TargetPoint(s); } catch { continue; }

            foreach (var v in _viewers)
            {
                if (!CanSee(v, target, s.Root, maxDist)) continue;
                s.SeenNow = true;
                if (!s.Known) { s.Known = true; s.FoundAt = now; }
                s.LastSeen = target;
                break;
            }

            // Looking straight at the remembered spot and the treasure is not there (a wandering dice
            // walked off): forget it until it is seen again.
            if (!s.SeenNow && s.Known && (target - s.LastSeen).sqrMagnitude > 4f)
            {
                foreach (var v in _viewers)
                    if (CanSee(v, s.LastSeen, null, maxDist * 0.6f)) { s.Known = false; break; }
            }
        }
    }

    private static Vector3 TargetPoint(Spot s)
    {
        if (s.Col != null)
        {
            try
            {
                if (s.Col.enabled)
                {
                    var b = s.Col.bounds;
                    if (b.size.sqrMagnitude > 1e-4f) return b.center;
                }
            }
            catch { }
        }
        return s.Root.position + Vector3.up * 0.25f;
    }

    private static bool CanSee(Viewer v, Vector3 target, Transform targetRoot, float maxDist)
    {
        Vector3 d = target - v.Eye;
        float dist = d.magnitude;
        if (dist > maxDist) return false;
        if (dist < 0.05f) return true;

        if (v.Cam != null)
        {
            Vector3 vp = v.Cam.WorldToViewportPoint(target);
            if (vp.z <= 0f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return false;
        }
        else
        {
            // teammates: flat 110 degree cone in front of their body
            var f = new Vector2(v.Forward.x, v.Forward.z);
            var to = new Vector2(d.x, d.z);
            if (f.sqrMagnitude > 1e-4f && to.sqrMagnitude > 1e-4f && Vector2.Angle(f, to) > 55f) return false;
        }

        RaycastHit[] hits;
        try { hits = Physics.RaycastAll(v.Eye, d / dist, dist, -1, QueryTriggerInteraction.Ignore); }
        catch { return true; }
        if (hits == null) return true;

        foreach (var h in hits)
        {
            Transform t;
            try { t = h.collider != null ? h.collider.transform : null; } catch { continue; }
            if (t == null) continue;
            if (v.Root != null && t.IsChildOf(v.Root)) continue;              // own body / held item
            if (targetRoot != null && t.IsChildOf(targetRoot)) continue;      // the treasure itself
            if (h.distance >= dist - 0.3f) continue;                          // touching the target
            if (IsCharacter(t)) continue;                                     // people and monsters do not hide loot
            return false;
        }
        return true;
    }

    private static bool IsCharacter(Transform t)
    {
        try { return t.GetComponentInParent<PlayerEntity>() != null || t.GetComponentInParent<MonsterEntity>() != null; }
        catch { return false; }
    }

    // ---------- helpers ----------

    private static string TypeName(Il2CppSystem.Object o)
    {
        try { return o.GetIl2CppType().Name; } catch { return "?"; }
    }

    private static bool Alive(UnityEngine.Object o)
    {
        try { return o != null && !o.WasCollected; } catch { return false; }
    }

    private static bool Active(Component c)
    {
        try { return c.gameObject.activeInHierarchy; } catch { return false; }
    }
}
