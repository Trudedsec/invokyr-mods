using System;
using System.Collections.Generic;
using System.Linq;
using Entities;
using EnvironmentElements;
using UnityEngine;
using UnityEngine.AI;

namespace InvokyrRoomMap;

/// <summary>
/// The level layout. Room outlines (Room.roomBounds) decide which room a point belongs to;
/// the actual floor shape comes from the navmesh (or, if the client has none, from raycast scanning).
/// Rasterised once per level; only recoloured when exploration changes.
/// </summary>
internal sealed class LevelMap
{
    private struct RoomInfo
    {
        public int Id;
        public List<Bounds> Bounds;
        public Rect Rect;
        public float YMin, YMax;
        public float Area;
    }

    internal Texture2D Tex;
    internal float MinX, MinZ, Mpp = 0.25f;
    internal int W, H;
    internal int Count;
    internal float Grid = 10f;
    internal Rect KnownRect;
    internal string FloorSource = "none";

    internal bool Ready => Tex != null && Count > 0;

    private RoomInfo[] _rooms = Array.Empty<RoomInfo>();
    private short[] _pix;      // room index per pixel (from room bounds), -1 = none
    private bool[] _floor;     // walkable floor per pixel
    private Color32[] _colors;
    private List<int>[] _adj;
    private bool[] _explored, _known;
    private int _current = -1;
    private bool _dirty;
    private float _nextApply;
    private long _sig;
    private bool _lastReveal;

    // raycast fallback scanning
    private bool _scanning;
    private bool[] _roomScanned;
    private int _scanRoom = -1, _scanBounds, _scanX, _scanZ;
    private const int ScanStep = 2; // pixels per sample (0.5 m)

    private readonly Dictionary<int, int> _idToIdx = new();
    private readonly HashSet<int> _exploredIds = new();

    internal void Clear()
    {
        if (Tex != null) { try { UnityEngine.Object.Destroy(Tex); } catch { } }
        Tex = null;
        Count = 0;
        _rooms = Array.Empty<RoomInfo>();
        _exploredIds.Clear();
        _idToIdx.Clear();
        _sig = 0;
        _current = -1;
        _scanning = false;
    }

    // ---------- building ----------

    internal bool RefreshIfChanged()
    {
        var rooms = CollectRooms();
        long sig = rooms.Count;
        foreach (var r in rooms)
            sig = sig * 31 + r.Id * 7919L + r.Bounds.Count;
        if (sig == _sig) return false;

        bool anyShared = false;
        foreach (var r in rooms)
            if (_idToIdx.ContainsKey(r.Id)) { anyShared = true; break; }
        if (!anyShared) _exploredIds.Clear();

        _sig = sig;
        Build(rooms);
        Plugin.L.LogInfo($"Map built: {Count} rooms, {W}x{H} px @ {Mpp:F2} m/px, grid {Grid:F1} m, floor from {FloorSource}");
        return true;
    }

    private static List<RoomInfo> CollectRooms()
    {
        var result = new List<RoomInfo>();
        var source = new List<Room>();
        try
        {
            var all = Room.GetAll();
            if (all != null) for (int i = 0; i < all.Count; i++) source.Add(all[i]);
        }
        catch { }
        if (source.Count == 0)
        {
            try { foreach (var r in UnityEngine.Object.FindObjectsOfType<Room>()) source.Add(r); } catch { }
        }

        foreach (var room in source)
        {
            if (room == null) continue;
            var info = new RoomInfo { Bounds = new List<Bounds>() };
            try { info.Id = room.GetInstanceID(); } catch { continue; }

            try
            {
                var rb = room.roomBounds;
                if (rb != null) for (int i = 0; i < rb.Count; i++) info.Bounds.Add(rb[i]);
            }
            catch { }
            if (info.Bounds.Count == 0)
            {
                try
                {
                    var trig = room.roomTriggers;
                    if (trig != null)
                        for (int i = 0; i < trig.Count; i++)
                            if (trig[i] != null) info.Bounds.Add(trig[i].bounds);
                }
                catch { }
            }

            info.Bounds.RemoveAll(b => b.size.x < 0.5f || b.size.z < 0.5f);
            if (info.Bounds.Count == 0) continue;

            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            float y0 = float.MaxValue, y1 = float.MinValue, area = 0;
            foreach (var b in info.Bounds)
            {
                x0 = Mathf.Min(x0, b.min.x); z0 = Mathf.Min(z0, b.min.z);
                x1 = Mathf.Max(x1, b.max.x); z1 = Mathf.Max(z1, b.max.z);
                y0 = Mathf.Min(y0, b.min.y); y1 = Mathf.Max(y1, b.max.y);
                area += b.size.x * b.size.z;
            }
            info.Rect = Rect.MinMaxRect(x0, z0, x1, z1);
            info.YMin = y0; info.YMax = y1; info.Area = area;
            result.Add(info);
        }

        result.Sort((a, b) => b.Area.CompareTo(a.Area));
        return result;
    }

    private void Build(List<RoomInfo> rooms)
    {
        Count = rooms.Count;
        _rooms = rooms.ToArray();
        _idToIdx.Clear();
        for (int i = 0; i < Count; i++) _idToIdx[_rooms[i].Id] = i;
        _scanning = false;

        if (Count == 0)
        {
            if (Tex != null) UnityEngine.Object.Destroy(Tex);
            Tex = null;
            return;
        }

        float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
        foreach (var r in _rooms)
        {
            x0 = Mathf.Min(x0, r.Rect.xMin); z0 = Mathf.Min(z0, r.Rect.yMin);
            x1 = Mathf.Max(x1, r.Rect.xMax); z1 = Mathf.Max(z1, r.Rect.yMax);
        }
        x0 -= 1f; z0 -= 1f; x1 += 1f; z1 += 1f;

        Mpp = 0.25f;
        while ((x1 - x0) / Mpp > 2048f || (z1 - z0) / Mpp > 2048f) Mpp *= 1.5f;
        MinX = x0; MinZ = z0;
        W = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / Mpp));
        H = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / Mpp));

        _pix = new short[W * H];
        for (int i = 0; i < _pix.Length; i++) _pix[i] = -1;
        for (short idx = 0; idx < Count; idx++)
        {
            foreach (var b in _rooms[idx].Bounds)
            {
                PixelRange(b, out int px0, out int px1, out int pz0, out int pz1);
                for (int z = pz0; z <= pz1; z++)
                {
                    int row = z * W;
                    for (int x = px0; x <= px1; x++) _pix[row + x] = idx;
                }
            }
        }

        var sides = new List<float>();
        foreach (var r in _rooms) sides.Add(Mathf.Min(r.Rect.width, r.Rect.height));
        sides.Sort();
        Grid = Mathf.Max(3f, sides[sides.Count / 2]);

        _adj = new List<int>[Count];
        for (int i = 0; i < Count; i++) _adj[i] = new List<int>();
        for (int a = 0; a < Count; a++)
            for (int b = a + 1; b < Count; b++)
                if (SharesWall(_rooms[a], _rooms[b])) { _adj[a].Add(b); _adj[b].Add(a); }

        _explored = new bool[Count];
        _known = new bool[Count];
        for (int i = 0; i < Count; i++)
            if (_exploredIds.Contains(_rooms[i].Id)) _explored[i] = true;
        RecomputeKnown();

        // ---- floor shape ----
        _floor = new bool[W * H];
        int tris = RasteriseNavMesh();
        if (tris > 0)
        {
            FloorSource = $"navmesh ({tris} triangles)";
        }
        else
        {
            // No navmesh on this client: show room boxes until each room has been raycast-scanned.
            FloorSource = "raycast scan";
            for (int i = 0; i < _pix.Length; i++) _floor[i] = _pix[i] >= 0;
            _roomScanned = new bool[Count];
            _scanning = true;
            _scanRoom = -1;
        }

        if (Tex == null || Tex.width != W || Tex.height != H)
        {
            if (Tex != null) UnityEngine.Object.Destroy(Tex);
            Tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            Tex.filterMode = FilterMode.Bilinear;
            Tex.wrapMode = TextureWrapMode.Clamp;
            Tex.hideFlags = HideFlags.HideAndDontSave;
        }
        _colors = new Color32[W * H];
        _current = -1;
        _dirty = true;
        _nextApply = 0f;
    }

    private void PixelRange(Bounds b, out int px0, out int px1, out int pz0, out int pz1)
    {
        px0 = Mathf.Clamp(Mathf.FloorToInt((b.min.x - MinX) / Mpp), 0, W - 1);
        px1 = Mathf.Clamp(Mathf.CeilToInt((b.max.x - MinX) / Mpp) - 1, 0, W - 1);
        pz0 = Mathf.Clamp(Mathf.FloorToInt((b.min.z - MinZ) / Mpp), 0, H - 1);
        pz1 = Mathf.Clamp(Mathf.CeilToInt((b.max.z - MinZ) / Mpp) - 1, 0, H - 1);
    }

    private int RasteriseNavMesh()
    {
        Vector3[] verts;
        int[] idx;
        try
        {
            var tri = NavMesh.CalculateTriangulation();
            if (tri == null || tri.vertices == null || tri.indices == null) return 0;
            verts = tri.vertices.ToArray();
            idx = tri.indices.ToArray();
        }
        catch (Exception e)
        {
            Plugin.L.LogWarning("NavMesh triangulation unavailable: " + e.Message);
            return 0;
        }
        if (verts.Length == 0 || idx.Length < 3) return 0;

        int used = 0;
        for (int t = 0; t + 2 < idx.Length; t += 3)
        {
            int ia = idx[t], ib = idx[t + 1], ic = idx[t + 2];
            if ((uint)ia >= verts.Length || (uint)ib >= verts.Length || (uint)ic >= verts.Length) continue;
            Vector3 a = verts[ia], b = verts[ib], c = verts[ic];
            float ty = (a.y + b.y + c.y) / 3f;

            float ax = (a.x - MinX) / Mpp, az = (a.z - MinZ) / Mpp;
            float bx = (b.x - MinX) / Mpp, bz = (b.z - MinZ) / Mpp;
            float cx = (c.x - MinX) / Mpp, cz = (c.z - MinZ) / Mpp;

            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx))));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(ax, Mathf.Max(bx, cx))));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(az, Mathf.Min(bz, cz))));
            int z1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(az, Mathf.Max(bz, cz))));
            if (x0 > x1 || z0 > z1) continue;

            float area = (bx - ax) * (cz - az) - (bz - az) * (cx - ax);
            if (Mathf.Abs(area) < 1e-6f)
            {
                continue;
            }
            bool any = false;
            for (int z = z0; z <= z1; z++)
            {
                float pz = z + 0.5f;
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f;
                    float w0 = (bx - ax) * (pz - az) - (bz - az) * (px - ax);
                    float w1 = (cx - bx) * (pz - bz) - (cz - bz) * (px - bx);
                    float w2 = (ax - cx) * (pz - cz) - (az - cz) * (px - cx);
                    bool inside = area > 0 ? (w0 >= -0.5f && w1 >= -0.5f && w2 >= -0.5f) : (w0 <= 0.5f && w1 <= 0.5f && w2 <= 0.5f);
                    if (!inside) continue;
                    int i = z * W + x;
                    int room = _pix[i];
                    if (room < 0 || !YOk(room, ty)) continue;
                    _floor[i] = true;
                    any = true;
                }
            }
            if (any) used++;
        }
        return used;
    }

    /// <summary>Raycast fallback: scans rooms progressively, nearest to the player first.</summary>
    internal void StepScan(int currentRoom, int budget)
    {
        if (!_scanning || Count == 0) return;
        int done = 0;
        while (done < budget)
        {
            if (_scanRoom < 0)
            {
                _scanRoom = PickNextScanRoom(currentRoom);
                if (_scanRoom < 0) { _scanning = false; _dirty = true; return; }
                _scanBounds = 0; _scanX = -1; _scanZ = -1;
            }

            var room = _rooms[_scanRoom];
            if (_scanBounds >= room.Bounds.Count)
            {
                _roomScanned[_scanRoom] = true;
                _scanRoom = -1;
                _dirty = true;
                continue;
            }

            PixelRange(room.Bounds[_scanBounds], out int px0, out int px1, out int pz0, out int pz1);
            if (_scanX < 0) { _scanX = px0; _scanZ = pz0; }
            if (_scanZ > pz1) { _scanBounds++; _scanX = -1; continue; }
            if (_scanX > px1) { _scanZ += ScanStep; _scanX = px0; continue; }

            int sx = _scanX, sz = _scanZ;
            _scanX += ScanStep;
            done++;

            bool floor = ProbeFloor(room, MinX + (sx + ScanStep * 0.5f) * Mpp, MinZ + (sz + ScanStep * 0.5f) * Mpp);
            for (int dz = 0; dz < ScanStep && sz + dz < H; dz++)
                for (int dx = 0; dx < ScanStep && sx + dx < W; dx++)
                {
                    int i = (sz + dz) * W + sx + dx;
                    if (_pix[i] == _scanRoom) _floor[i] = floor;
                }
        }
        _dirty = true;
    }

    private int PickNextScanRoom(int currentRoom)
    {
        int best = -1, bestD = int.MaxValue;
        for (int i = 0; i < Count; i++)
        {
            if (_roomScanned[i]) continue;
            int d = currentRoom >= 0 ? RoomDistance(currentRoom, i) : 0;
            if (d < 0) d = 1000;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    private static bool ProbeFloor(RoomInfo room, float x, float z)
    {
        try
        {
            float top = room.YMax - 0.2f;
            float len = top - room.YMin + 1.5f;
            if (len <= 0.1f) return false;
            if (!Physics.Raycast(new Vector3(x, top, z), Vector3.down, out RaycastHit hit, len, -1, QueryTriggerInteraction.Ignore))
                return false;
            if (hit.normal.y < 0.6f || hit.point.y > room.YMin + 1.5f) return false;
            // something solid at chest height => wall / furniture
            return !Physics.CheckSphere(hit.point + Vector3.up * 1.0f, 0.2f, -1, QueryTriggerInteraction.Ignore);
        }
        catch
        {
            return true;
        }
    }

    private static bool SharesWall(RoomInfo a, RoomInfo b)
    {
        if (!YOverlap(a, b)) return false;
        float ox = Mathf.Min(a.Rect.xMax, b.Rect.xMax) - Mathf.Max(a.Rect.xMin, b.Rect.xMin);
        float oz = Mathf.Min(a.Rect.yMax, b.Rect.yMax) - Mathf.Max(a.Rect.yMin, b.Rect.yMin);
        return (ox > -0.75f && oz >= 1f) || (oz > -0.75f && ox >= 1f);
    }

    private static bool YOverlap(RoomInfo a, RoomInfo b)
        => Mathf.Min(a.YMax, b.YMax) - Mathf.Max(a.YMin, b.YMin) > -1.5f;

    // ---------- queries ----------

    internal int RoomAt(Vector3 pos, Entity fallback = null)
    {
        if (Count == 0) return -1;
        int px = Mathf.FloorToInt((pos.x - MinX) / Mpp);
        int pz = Mathf.FloorToInt((pos.z - MinZ) / Mpp);
        if (px >= 0 && pz >= 0 && px < W && pz < H)
        {
            int v = _pix[pz * W + px];
            if (v >= 0 && YOk(v, pos.y)) return v;
        }

        for (int i = Count - 1; i >= 0; i--)
        {
            if (!YOk(i, pos.y)) continue;
            foreach (var b in _rooms[i].Bounds)
                if (pos.x >= b.min.x - 0.6f && pos.x <= b.max.x + 0.6f && pos.z >= b.min.z - 0.6f && pos.z <= b.max.z + 0.6f)
                    return i;
        }

        if (fallback != null)
        {
            try
            {
                var room = fallback.currentRoom;
                if (room != null && _idToIdx.TryGetValue(room.GetInstanceID(), out int idx)) return idx;
            }
            catch { }
        }
        return -1;
    }

    private bool YOk(int idx, float y) => y >= _rooms[idx].YMin - 2.5f && y <= _rooms[idx].YMax + 2.5f;

    /// <summary>Rooms apart on the level grid: 0 same room, 1 = the 3x3 block around you, 2 = 5x5. -1 unknown.</summary>
    internal int RoomDistance(int a, int b)
    {
        if (a < 0 || b < 0 || a >= Count || b >= Count) return -1;
        if (a == b) return 0;
        var ra = _rooms[a].Rect; var rb = _rooms[b].Rect;
        float gx = Mathf.Max(0f, Mathf.Max(ra.xMin - rb.xMax, rb.xMin - ra.xMax));
        float gz = Mathf.Max(0f, Mathf.Max(ra.yMin - rb.yMax, rb.yMin - ra.yMax));
        int d = 1 + Mathf.RoundToInt(Mathf.Max(gx, gz) / Grid);
        if (!YOverlap(_rooms[a], _rooms[b])) d += 1;
        return d;
    }

    // ---------- exploration ----------

    internal void MarkExplored(int idx)
    {
        if (idx < 0 || idx >= Count || _explored[idx]) return;
        _explored[idx] = true;
        _exploredIds.Add(_rooms[idx].Id);
        _known[idx] = false;
        foreach (var n in _adj[idx]) if (!_explored[n]) _known[n] = true;
        _dirty = true;
    }

    internal void SetCurrent(int idx)
    {
        if (idx == _current) return;
        _current = idx;
        _dirty = true;
        _nextApply = 0f;
    }

    private void RecomputeKnown()
    {
        for (int i = 0; i < Count; i++) _known[i] = false;
        for (int i = 0; i < Count; i++)
            if (_explored[i])
                foreach (var n in _adj[i]) if (!_explored[n]) _known[n] = true;
    }

    // ---------- texture ----------

    private static readonly Color32 Clear0 = new(0, 0, 0, 0);
    private static readonly Color32 ExpFill = new(46, 120, 106, 185);
    private static readonly Color32 ExpEdge = new(150, 230, 205, 255);
    private static readonly Color32 CurFill = new(66, 165, 140, 215);
    private static readonly Color32 CurEdge = new(210, 255, 240, 255);
    private static readonly Color32 KnownFill = new(62, 70, 84, 105);
    private static readonly Color32 KnownEdge = new(125, 135, 150, 170);

    internal void UpdateTexture()
    {
        bool reveal = Cfg.RevealLayout.Value;
        if (reveal != _lastReveal) { _lastReveal = reveal; _dirty = true; _nextApply = 0f; }
        if (!_dirty || !Ready || Time.unscaledTime < _nextApply) return;
        _dirty = false;
        _nextApply = Time.unscaledTime + 0.25f;

        for (int z = 0; z < H; z++)
        {
            int row = z * W;
            for (int x = 0; x < W; x++)
            {
                int i = row + x;
                int v = _pix[i];
                if (v < 0 || !_floor[i]) { _colors[i] = Clear0; continue; }

                bool cur = v == _current, exp = _explored[v], known = _known[v] || reveal;
                if (!cur && !exp && !known) { _colors[i] = Clear0; continue; }

                // wall edge = floor pixel next to non-floor
                bool edge = x == 0 || x == W - 1 || z == 0 || z == H - 1
                    || !_floor[i - 1] || !_floor[i + 1] || !_floor[i - W] || !_floor[i + W];

                if (cur) _colors[i] = edge ? CurEdge : CurFill;
                else if (exp) _colors[i] = edge ? ExpEdge : ExpFill;
                else _colors[i] = edge ? KnownEdge : KnownFill;
            }
        }
        Tex.SetPixels32(_colors);
        Tex.Apply(false);

        bool any = false;
        float x0 = 0, z0 = 0, x1 = 0, z1 = 0;
        for (int i = 0; i < Count; i++)
        {
            if (!(_explored[i] || _known[i] || reveal || i == _current)) continue;
            var r = _rooms[i].Rect;
            if (!any) { x0 = r.xMin; z0 = r.yMin; x1 = r.xMax; z1 = r.yMax; any = true; }
            else { x0 = Mathf.Min(x0, r.xMin); z0 = Mathf.Min(z0, r.yMin); x1 = Mathf.Max(x1, r.xMax); z1 = Mathf.Max(z1, r.yMax); }
        }
        KnownRect = any ? Rect.MinMaxRect(x0, z0, x1, z1) : new Rect(MinX, MinZ, W * Mpp, H * Mpp);
    }
}
