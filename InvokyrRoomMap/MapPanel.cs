using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace InvokyrRoomMap;

/// <summary>
/// One map view (corner minimap or full map). Built from uGUI so panning/rotation happen on the GPU
/// every frame; RectMask2D clips the rotated map to the panel.
/// </summary>
internal sealed class MapPanel
{
    private static readonly Color SelfColor = new(0.31f, 0.78f, 1f);
    private static readonly Color MateColor = new(0.35f, 0.86f, 0.47f);
    private static readonly Color EnemyColor = new(0.92f, 0.27f, 0.27f);
    private static readonly Color MimicColor = new(0.86f, 0.31f, 1f);
    private static readonly Color ConeColor = new(0.30f, 0.80f, 0.90f);
    private static readonly Color FrameColor = new(1f, 1f, 1f, 0.28f);
    private static readonly Color EditFrameColor = new(1f, 0.80f, 0.22f, 1f);

    private readonly GameObject _go;
    private readonly RectTransform _frame;
    private readonly RectTransform _rotor;
    private readonly RawImage _map;
    private readonly RawImage _cone;
    private readonly Image _frameImg;
    private readonly RectTransform _overlay;
    private readonly CanvasGroup _group;
    private readonly List<Image> _pool = new();
    private float _size;

    internal MapPanel(Transform canvas, string name)
    {
        _go = new GameObject(name);
        _go.transform.SetParent(canvas, false);
        _frame = _go.AddComponent<RectTransform>();
        _frame.anchorMin = _frame.anchorMax = Vector2.zero;
        _frame.pivot = new Vector2(0.5f, 0.5f);
        _group = _go.AddComponent<CanvasGroup>();
        _group.interactable = false;
        _group.blocksRaycasts = false;
        _frameImg = _go.AddComponent<Image>();
        _frameImg.color = FrameColor;
        _frameImg.raycastTarget = false;

        var inner = NewRect("inner", _frame);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(1.5f, 1.5f); inner.offsetMax = new Vector2(-1.5f, -1.5f);
        var bg = inner.gameObject.AddComponent<Image>();
        bg.color = new Color(0.035f, 0.045f, 0.06f, 0.78f);
        bg.raycastTarget = false;
        inner.gameObject.AddComponent<RectMask2D>();

        _rotor = NewRect("rotor", inner);
        _rotor.anchorMin = _rotor.anchorMax = new Vector2(0.5f, 0.5f);
        _rotor.sizeDelta = Vector2.zero;

        var mapRt = NewRect("map", _rotor);
        mapRt.anchorMin = mapRt.anchorMax = new Vector2(0.5f, 0.5f);
        mapRt.pivot = Vector2.zero;
        _map = mapRt.gameObject.AddComponent<RawImage>();
        _map.raycastTarget = false;

        // view cone, part of the map layer (rotates with it, under every marker)
        var coneRt = NewRect("cone", _rotor);
        coneRt.anchorMin = coneRt.anchorMax = new Vector2(0.5f, 0.5f);
        coneRt.pivot = new Vector2(0.5f, 0f);
        _cone = coneRt.gameObject.AddComponent<RawImage>();
        _cone.raycastTarget = false;
        _cone.color = ConeColor;

        _overlay = NewRect("overlay", inner);
        _overlay.anchorMin = _overlay.anchorMax = new Vector2(0.5f, 0.5f);
        _overlay.sizeDelta = Vector2.zero;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<RectTransform>();
    }

    internal void SetVisible(bool v)
    {
        if (_go.activeSelf != v) _go.SetActive(v);
    }

    /// <summary>Screen rectangle of the panel (pixels from bottom-left).</summary>
    internal Rect ScreenRect => new(_frame.anchoredPosition - _frame.sizeDelta * 0.5f, _frame.sizeDelta);

    /// <summary>Place the panel; centre is in screen pixels from bottom-left.</summary>
    internal void Layout(Vector2 centre, float size, float opacity, bool editing = false)
    {
        _frameImg.color = editing ? EditFrameColor : FrameColor;
        _size = size;
        _frame.anchoredPosition = centre;
        _frame.sizeDelta = new Vector2(size, size);
        _group.alpha = Mathf.Clamp01(opacity);
    }

    /// <param name="centre">World XZ shown at the panel centre.</param>
    /// <param name="rotDeg">Map rotation (counter-clockwise degrees). Your yaw for heading-up, 0 for north-up.</param>
    /// <param name="scale">Screen pixels per metre.</param>
    /// <param name="addons">Markers from addon plugins (RoomMapApi).</param>
    /// <param name="isMini">True for the corner minimap, false for the full map.</param>
    internal void Draw(LevelMap map, Vector2 centre, float rotDeg, float scale, Vector3 selfPos, float selfYaw, List<Marker> markers,
        List<MapMarker> addons, bool isMini)
    {
        Icons.Ensure();

        _map.texture = map.Tex;
        var mrt = _map.rectTransform;
        mrt.sizeDelta = new Vector2(map.W * map.Mpp * scale, map.H * map.Mpp * scale);
        mrt.anchoredPosition = new Vector2((map.MinX - centre.x) * scale, (map.MinZ - centre.y) * scale);
        _rotor.localEulerAngles = new Vector3(0f, 0f, rotDeg);

        bool cone = Cfg.ShowViewCone.Value && Vision.Valid && Vision.ConeTex != null;
        if (_cone.gameObject.activeSelf != cone) _cone.gameObject.SetActive(cone);
        if (cone)
        {
            var crt = _cone.rectTransform;
            _cone.texture = Vision.ConeTex;
            crt.sizeDelta = new Vector2(Vision.Range * 2f * scale, Vision.Range * scale);
            crt.anchoredPosition = new Vector2((Vision.Eye.x - centre.x) * scale, (Vision.Eye.z - centre.y) * scale);
            crt.localEulerAngles = new Vector3(0f, 0f, -Vision.Yaw);
        }

        float rad = rotDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
        float half = _size * 0.5f - 8f;
        int used = 0;

        DrawAddons(ref used, addons, MarkerLayer.BelowUnits, isMini, centre, scale, cos, sin, half, rotDeg);

        // enemies first, then teammates, self last so it is drawn on top
        for (int pass = 0; pass < 3; pass++)
        {
            foreach (var m in markers)
            {
                int p = m.Kind == MarkerKind.Teammate ? 1 : 0;
                if (p != pass) continue;
                Place(ref used, m.Pos, m.Kind, m.Alpha, m.Stale, centre, scale, cos, sin, half, 0f, rotDeg);
            }
            if (pass == 2)
                Place(ref used, selfPos, MarkerKind.Self, 1f, false, centre, scale, cos, sin, half, selfYaw, rotDeg);
        }

        DrawAddons(ref used, addons, MarkerLayer.AboveUnits, isMini, centre, scale, cos, sin, half, rotDeg);

        for (int i = used; i < _pool.Count; i++)
            if (_pool[i].gameObject.activeSelf) _pool[i].gameObject.SetActive(false);
    }

    private void Place(ref int used, Vector3 world, MarkerKind kind, float alpha, bool stale,
        Vector2 centre, float scale, float cos, float sin, float half, float selfYaw, float rotDeg)
    {
        float dx = (world.x - centre.x) * scale, dy = (world.z - centre.y) * scale;
        float x = dx * cos - dy * sin;
        float y = dx * sin + dy * cos;

        bool off = Mathf.Abs(x) > half || Mathf.Abs(y) > half;
        if (off)
        {
            float t = half / Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            x *= t; y *= t;
        }

        var img = Get(used++);
        var rt = img.rectTransform;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);

        Color col = kind switch
        {
            MarkerKind.Self => SelfColor,
            MarkerKind.Teammate => MateColor,
            MarkerKind.Mimic => MimicColor,
            _ => EnemyColor,
        };
        col.a = alpha;
        img.color = col;

        if (off)
        {
            // edge pointer showing where the off-screen unit is
            img.sprite = Icons.Triangle;
            rt.sizeDelta = new Vector2(10f, 10f);
            rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(y, x) * Mathf.Rad2Deg - 90f);
            return;
        }

        switch (kind)
        {
            case MarkerKind.Self:
                img.sprite = Icons.Arrow;
                rt.sizeDelta = new Vector2(16f, 16f);
                rt.localEulerAngles = new Vector3(0f, 0f, rotDeg - selfYaw);
                break;
            case MarkerKind.Teammate:
                img.sprite = Icons.Circle;
                rt.sizeDelta = new Vector2(10f, 10f);
                rt.localEulerAngles = Vector3.zero;
                break;
            case MarkerKind.Mimic:
                img.sprite = stale ? Icons.Ring : Icons.Diamond;
                rt.sizeDelta = new Vector2(14f, 14f);
                rt.localEulerAngles = Vector3.zero;
                break;
            default:
                img.sprite = stale ? Icons.Ring : Icons.Circle;
                rt.sizeDelta = new Vector2(10f, 10f);
                rt.localEulerAngles = Vector3.zero;
                break;
        }
    }

    private void DrawAddons(ref int used, List<MapMarker> addons, MarkerLayer layer, bool isMini,
        Vector2 centre, float scale, float cos, float sin, float half, float rotDeg)
    {
        if (addons == null) return;
        foreach (var m in addons)
        {
            if (m.Layer != layer || (isMini ? !m.ShowOnMinimap : !m.ShowOnFullMap)) continue;

            float dx = (m.Position.x - centre.x) * scale, dy = (m.Position.z - centre.y) * scale;
            float x = dx * cos - dy * sin;
            float y = dx * sin + dy * cos;
            bool off = Mathf.Abs(x) > half || Mathf.Abs(y) > half;
            bool sized = m.SizeMetres.x > 0f && m.SizeMetres.y > 0f;
            // world-sized shapes (cones, areas) are clipped by the panel mask rather than hidden
            if (off && !sized && !m.EdgePointer) continue;

            Image img;
            RectTransform rt;
            if (off && !sized)
            {
                float t = half / Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                x *= t; y *= t;
                img = Get(used++);
                rt = img.rectTransform;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(x, y);
                rt.sizeDelta = new Vector2(10f, 10f);
                rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(y, x) * Mathf.Rad2Deg - 90f);
                img.sprite = Icons.Triangle;
                img.color = m.Color;
                continue;
            }

            if (m.Ping >= 0f && m.Ping < 1f)
            {
                var ping = Get(used++);
                var prt = ping.rectTransform;
                prt.pivot = new Vector2(0.5f, 0.5f);
                prt.anchoredPosition = new Vector2(x, y);
                float sz = 12f + 34f * m.Ping;
                prt.sizeDelta = new Vector2(sz, sz);
                prt.localEulerAngles = Vector3.zero;
                ping.sprite = Icons.Ring;
                var pc = m.Color; pc.a *= (1f - m.Ping) * 0.9f;
                ping.color = pc;
            }

            img = Get(used++);
            rt = img.rectTransform;
            rt.pivot = m.Pivot;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = sized ? m.SizeMetres * scale : m.SizePixels;
            rt.localEulerAngles = new Vector3(0f, 0f, m.Rotate ? rotDeg - m.Yaw : 0f);
            img.sprite = m.Sprite;
            img.color = m.Color;
        }
    }

    private Image Get(int i)
    {
        while (_pool.Count <= i)
        {
            var rt = NewRect("marker", _overlay);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            _pool.Add(img);
        }
        var r = _pool[i];
        if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
        return r;
    }
}
