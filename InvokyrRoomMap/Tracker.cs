using System;
using System.Collections.Generic;
using _200_Dev.Entities;
using Entities.Monster;
using Entities.Player;
using UnityEngine;

namespace InvokyrRoomMap;

internal enum MarkerKind { Self, Teammate, Enemy, Mimic }

internal struct Marker
{
    public Vector3 Pos;
    public MarkerKind Kind;
    public float Alpha;
    public bool Stale; // last known position, no longer heard
}

/// <summary>
/// Enemy tracking. Depending on EnemyReveal an enemy is shown while it is in your view cone (Vision),
/// within hearing range (N rooms away, fewer while sprinting), or either. Once it drops out it stays
/// at its last known spot and fades out over ForgetSeconds. Teammates are always tracked.
/// </summary>
internal sealed class Tracker
{
    private sealed class Track
    {
        public MonsterEntity Monster;
        public string TypeName;
        public string ObjectName;
        public bool Mimic;
        public bool Ignored;
        public bool Present;      // still in the game's monster list
        public bool Heard;
        public bool HasPos;
        public Vector3 Shown;     // smoothed position drawn on the map
        public Vector3 LastKnown;
        public float LastHeard = -999f;
        public int LastDistance = -1;
    }

    private sealed class Mate
    {
        public PlayerEntity Player;
        public Vector3 Shown;
        public bool HasPos;
    }

    private readonly Dictionary<IntPtr, Track> _tracks = new();
    private readonly Dictionary<IntPtr, Mate> _mates = new();
    private readonly HashSet<string> _loggedTypes = new();
    private readonly List<IntPtr> _remove = new();
    private float _nextMonsterRefresh, _nextPlayerRefresh, _nextDebug;

    internal readonly List<Marker> Markers = new();

    internal void Clear()
    {
        _tracks.Clear();
        _mates.Clear();
        Markers.Clear();
    }

    internal void Update(LevelMap map, PlayerEntity me, int myRoom, int range)
    {
        float now = Time.time;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        float k = 1f - Mathf.Exp(-18f * dt);
        Markers.Clear();

        if (now >= _nextMonsterRefresh) { _nextMonsterRefresh = now + 0.5f; RefreshMonsters(); }
        if (now >= _nextPlayerRefresh) { _nextPlayerRefresh = now + 1f; RefreshPlayers(me); }

        // ---- teammates ----
        _remove.Clear();
        foreach (var kv in _mates)
        {
            var m = kv.Value;
            if (!Alive(m.Player)) { _remove.Add(kv.Key); continue; }
            Vector3 pos;
            try { pos = m.Player.transform.position; } catch { _remove.Add(kv.Key); continue; }

            if (Cfg.ShareExploration.Value) map.MarkExplored(map.RoomAt(pos, m.Player));

            m.Shown = !m.HasPos || (m.Shown - pos).sqrMagnitude > 64f ? pos : Vector3.Lerp(m.Shown, pos, k);
            m.HasPos = true;
            if (Cfg.ShowTeammates.Value)
                Markers.Add(new Marker { Pos = m.Shown, Kind = MarkerKind.Teammate, Alpha = 1f });
        }
        foreach (var key in _remove) _mates.Remove(key);

        // ---- enemies ----
        float forget = Mathf.Max(0.1f, Cfg.ForgetSeconds.Value);
        _remove.Clear();
        foreach (var kv in _tracks)
        {
            var t = kv.Value;
            if (t.Ignored) { if (!t.Present) _remove.Add(kv.Key); continue; }
            bool alive = t.Present && Alive(t.Monster) && Active(t.Monster) && !Despawned(t.Monster);
            t.Heard = false;
            t.LastDistance = -1;

            if (alive)
            {
                Vector3 pos;
                try { pos = t.Monster.transform.position; } catch { alive = false; pos = default; }
                if (alive)
                {
                    int room = map.RoomAt(pos, t.Monster);
                    int d = map.RoomDistance(myRoom, room);
                    t.LastDistance = d;
                    var mode = Cfg.EnemyReveal.Value;
                    bool heard = mode != RevealMode.Sight && d >= 0 && d <= range;
                    if (!heard && mode != RevealMode.Hearing) heard = Vision.InSight(pos + Vector3.up * 0.8f);
                    if (t.Mimic && Cfg.MimicAlwaysVisible.Value) heard = true;

                    if (heard)
                    {
                        t.Heard = true;
                        t.LastKnown = pos;
                        t.LastHeard = now;
                        t.Shown = !t.HasPos || (t.Shown - pos).sqrMagnitude > 64f ? pos : Vector3.Lerp(t.Shown, pos, k);
                        t.HasPos = true;
                    }
                }
            }

            float alpha = t.Heard ? 1f : 1f - (now - t.LastHeard) / forget;
            if (alpha <= 0f)
            {
                if (!t.Present) _remove.Add(kv.Key);
                continue;
            }
            if (!t.HasPos) continue;
            if (!t.Heard) t.Shown = t.LastKnown;

            Markers.Add(new Marker
            {
                Pos = t.Shown,
                Kind = t.Mimic ? MarkerKind.Mimic : MarkerKind.Enemy,
                Alpha = t.Heard ? 1f : Mathf.Clamp01(alpha) * 0.75f,
                Stale = !t.Heard,
            });
        }
        foreach (var key in _remove) _tracks.Remove(key);

        if (Cfg.DebugLog.Value && now >= _nextDebug)
        {
            _nextDebug = now + 3f;
            Plugin.L.LogInfo($"[track] myRoom={myRoom} range={range} rooms={map.Count} grid={map.Grid:F1} monsters={_tracks.Count} mates={_mates.Count}");
            foreach (var t in _tracks.Values)
                Plugin.L.LogInfo($"[track]   {t.TypeName} \"{t.ObjectName}\" ignored={t.Ignored} mimic={t.Mimic} heard={t.Heard} dist={t.LastDistance} present={t.Present}");
        }
    }

    private void RefreshMonsters()
    {
        foreach (var t in _tracks.Values) t.Present = false;

        var list = new List<MonsterEntity>();
        try
        {
            var em = EntityManager.Instance;
            var src = em != null ? em.MonsterEntities : null;
            if (src != null)
                for (int i = 0; i < src.Count; i++) list.Add(src[i]);
        }
        catch { }

        if (list.Count == 0)
        {
            try
            {
                foreach (var m in UnityEngine.Object.FindObjectsOfType<MonsterEntity>()) list.Add(m);
            }
            catch { }
        }

        foreach (var m in list)
        {
            if (!Alive(m)) continue;
            IntPtr key = m.Pointer;
            if (!_tracks.TryGetValue(key, out var t))
            {
                string type = "?", name = "";
                try { type = m.GetIl2CppType().Name; } catch { }
                try { name = m.gameObject.name; } catch { }
                t = new Track { Monster = m, TypeName = type, ObjectName = name };
                _tracks[key] = t;
                bool ign = Cfg.IsIgnored(type, name), mim = Cfg.IsMimic(type);
                if (_loggedTypes.Add(type + "|" + name))
                    Plugin.L.LogInfo($"Monster seen: {type} \"{name}\"{(ign ? "  (ignored)" : mim ? "  (flagged as mimic)" : "")}");
            }
            t.Monster = m;
            t.Mimic = Cfg.IsMimic(t.TypeName);
            t.Ignored = Cfg.IsIgnored(t.TypeName, t.ObjectName);
            t.Present = true;
        }
    }

    private void RefreshPlayers(PlayerEntity me)
    {
        IntPtr mePtr = me != null ? me.Pointer : IntPtr.Zero;
        try
        {
            foreach (var p in UnityEngine.Object.FindObjectsOfType<PlayerEntity>())
            {
                if (!Alive(p) || p.Pointer == mePtr) continue;
                if (!_mates.ContainsKey(p.Pointer)) _mates[p.Pointer] = new Mate { Player = p };
            }
        }
        catch { }
    }

    private static bool Alive(UnityEngine.Object o)
    {
        try { return o != null && !o.WasCollected; } catch { return false; }
    }

    private static bool Despawned(MonsterEntity m)
    {
        try { return m.isDespawned; } catch { return false; }
    }

    private static bool Active(Component c)
    {
        try { return c.gameObject.activeInHierarchy; } catch { return false; }
    }
}
