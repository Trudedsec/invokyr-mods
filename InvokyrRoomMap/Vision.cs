using System;
using System.Collections.Generic;
using Entities.Monster;
using Entities.Player;
using UnityEngine;

namespace InvokyrRoomMap;

/// <summary>
/// What the local player can see: a fan of rays across the camera's horizontal field of view, at eye
/// height, each stopped by the first wall it hits. Only walls block (tall, wide, solid colliders);
/// furniture below eye height, loose objects and characters don't. The same fan is drawn on the map
/// and decides which enemies (and, through RoomMapApi, which treasure) you can see.
/// </summary>
internal static class Vision
{
    private const int Rays = 72;
    private const int TexW = 160, TexH = 80; // fan radius = TexH pixels = SightRange metres
    private const float MinWallWidth = 0.9f;

    private static readonly float[] Dist = new float[Rays + 1];
    private static readonly Dictionary<IntPtr, bool> WallCache = new();
    private static readonly Color32[] Px = new Color32[TexW * TexH];
    private static float _next;

    internal static bool Valid { get; private set; }
    internal static Vector3 Eye { get; private set; }
    internal static float FeetY { get; private set; }
    internal static float Yaw { get; private set; }
    internal static float Fov { get; private set; } = 90f;
    internal static float Range { get; private set; } = 10f;
    internal static Texture2D ConeTex { get; private set; }

    internal static void Clear()
    {
        Valid = false;
        WallCache.Clear();
    }

    internal static void Update(PlayerEntity me, Vector3 feet)
    {
        float now = Time.unscaledTime;
        if (Valid && now < _next) return;
        _next = now + 0.08f;

        var cam = Camera.main;
        Vector3 f = cam != null ? cam.transform.forward : me.transform.forward;
        if (f.x * f.x + f.z * f.z > 1e-6f) Yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        if (cam != null)
        {
            // Camera.fieldOfView is vertical; the fan uses the horizontal one
            float v = cam.fieldOfView * Mathf.Deg2Rad;
            Fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(v * 0.5f) * cam.aspect) * Mathf.Rad2Deg, 30f, 170f);
        }
        Range = Mathf.Clamp(Cfg.SightRange.Value, 2f, 60f);
        FeetY = feet.y;
        Vector3 eye = cam != null ? cam.transform.position : feet + Vector3.up * 1.6f;
        Eye = eye;

        if (WallCache.Count > 8000) WallCache.Clear();
        Transform self = null;
        try { self = me.transform; } catch { }
        for (int i = 0; i <= Rays; i++)
        {
            float a = (Yaw - Fov * 0.5f + Fov * i / Rays) * Mathf.Deg2Rad;
            Dist[i] = Cast(eye, new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), Range, self);
        }
        Valid = true;

        if (Cfg.ShowViewCone.Value) PaintCone();
    }

    /// <summary>Distance to the first wall along a ray, or <paramref name="range"/> if none.</summary>
    private static float Cast(Vector3 from, Vector3 dir, float range, Transform ignore)
    {
        RaycastHit[] hits;
        try { hits = Physics.RaycastAll(from, dir, range, -1, QueryTriggerInteraction.Ignore); }
        catch { return range; }
        if (hits == null) return range;
        float best = range;
        foreach (var h in hits)
        {
            if (h.distance >= best) continue;
            Collider c;
            try { c = h.collider; } catch { continue; }
            if (!IsWall(c, ignore)) continue;
            best = h.distance;
        }
        return best;
    }

    internal static bool IsWall(Collider c, Transform ignore)
    {
        if (c == null) return false;
        try
        {
            if (ignore != null && c.transform.IsChildOf(ignore)) return false;
            IntPtr key = c.Pointer;
            if (WallCache.TryGetValue(key, out bool wall)) return wall;

            wall = true;
            var rb = c.attachedRigidbody;
            if (rb != null && !rb.isKinematic) wall = false;                     // loose objects
            else
            {
                var size = c.bounds.size;
                if (size.y < Cfg.WallMinHeight.Value) wall = false;               // furniture
                else if (Mathf.Max(size.x, size.z) < MinWallWidth) wall = false;  // lamps, poles
                else if (c.GetComponentInParent<PlayerEntity>() != null
                      || c.GetComponentInParent<MonsterEntity>() != null) wall = false;
            }
            WallCache[key] = wall;
            return wall;
        }
        catch { return false; }
    }

    /// <summary>True if no wall stands between the two points.</summary>
    internal static bool LineOfSight(Vector3 from, Vector3 to, Transform ignoreA, Transform ignoreB)
    {
        Vector3 d = to - from;
        float dist = d.magnitude;
        if (dist < 0.05f) return true;
        RaycastHit[] hits;
        try { hits = Physics.RaycastAll(from, d / dist, dist, -1, QueryTriggerInteraction.Ignore); }
        catch { return true; }
        if (hits == null) return true;
        foreach (var h in hits)
        {
            if (h.distance >= dist - 0.3f) continue; // touching the target
            Collider c;
            try { c = h.collider; } catch { continue; }
            if (c == null) continue;
            try { if (ignoreB != null && c.transform.IsChildOf(ignoreB)) continue; } catch { continue; }
            if (IsWall(c, ignoreA)) return false;
        }
        return true;
    }

    /// <summary>True if the point is inside your current view: within range and field of view, not behind a wall, on your floor.</summary>
    internal static bool InSight(Vector3 p)
    {
        if (!Valid) return false;
        if (Mathf.Abs(p.y - FeetY) > 3f) return false;
        float dx = p.x - Eye.x, dz = p.z - Eye.z;
        float d = Mathf.Sqrt(dx * dx + dz * dz);
        if (d < 0.6f) return true;
        if (d > Range + 0.4f) return false;
        float rel = Mathf.DeltaAngle(Yaw, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
        if (Mathf.Abs(rel) > Fov * 0.5f) return false;
        float t = (rel + Fov * 0.5f) / Fov * Rays;
        int i0 = Mathf.Clamp(Mathf.FloorToInt(t), 0, Rays), i1 = Mathf.Min(i0 + 1, Rays);
        return d <= Mathf.Min(Dist[i0], Dist[i1]) + 0.4f;
    }

    // ---------- cone texture ----------

    private static void PaintCone()
    {
        if (ConeTex == null)
        {
            ConeTex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
        }

        float half = Fov * 0.5f;
        float pxPerM = TexH / Range;
        float cx = TexW * 0.5f;
        for (int y = 0; y < TexH; y++)
        {
            float py = y + 0.5f;
            for (int x = 0; x < TexW; x++)
            {
                float px = x + 0.5f - cx;
                float d = Mathf.Sqrt(px * px + py * py);
                float a = 0f;
                if (d <= TexH)
                {
                    float ang = Mathf.Atan2(px, py) * Mathf.Rad2Deg; // 0 = straight ahead
                    if (ang >= -half && ang <= half)
                    {
                        float t = (ang + half) / Fov * Rays;
                        int i0 = Mathf.Clamp((int)t, 0, Rays - 1);
                        float lim = Mathf.Lerp(Dist[i0], Dist[i0 + 1], t - i0) * pxPerM;
                        if (d <= lim)
                        {
                            a = Mathf.Lerp(0.38f, 0.12f, d / TexH);
                            float edge = lim - d;                              // far edge: wall or range
                            if (edge < 1.6f) a = Mathf.Max(a, 0.7f);
                            float side = (half - Mathf.Abs(ang)) * Mathf.Deg2Rad * d; // soft sides
                            if (side < 1.2f) a *= Mathf.Clamp01(side / 1.2f);
                        }
                    }
                }
                Px[y * TexW + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        ConeTex.SetPixels32(Px);
        ConeTex.Apply(false);
    }
}
