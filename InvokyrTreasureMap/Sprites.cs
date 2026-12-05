using System;
using UnityEngine;

namespace InvokyrTreasureMap;

/// <summary>Marker sprites generated at runtime (no asset bundle needed).</summary>
internal static class Sprites
{
    internal static Sprite Die, Box;

    internal static void Ensure()
    {
        if (Die != null) return;
        const int n = 48;
        // Die: rounded square with five pips cut out
        Die = Make(n, n, (x, y) => InRoundRect(x, y, n, 2f, 9f) && !IsPip(x, y, n), new Vector2(0.5f, 0.5f));
        // Box: square outline with a lid line across the upper third
        Box = Make(n, n, (x, y) => InRoundRect(x, y, n, 2f, 5f)
            && (!InRoundRect(x, y, n, 8f, 2f) || Mathf.Abs(y - n * 0.64f) < 3f), new Vector2(0.5f, 0.5f));
    }

    private static Sprite _cone;
    private static float _coneAngle = -1f;

    /// <summary>
    /// View cone fan pointing up with its tip at the bottom centre (pivot 0.5, 0). Twice as wide as
    /// tall; the fan's radius is the full height. Rebuilt when the angle changes by 2 degrees or more.
    /// </summary>
    internal static Sprite Cone(float angleDeg)
    {
        angleDeg = Mathf.Clamp(angleDeg, 10f, 170f);
        if (_cone != null && Mathf.Abs(angleDeg - _coneAngle) < 2f) return _cone;
        if (_cone != null) { try { UnityEngine.Object.Destroy(_cone.texture); UnityEngine.Object.Destroy(_cone); } catch { } }
        _coneAngle = angleDeg;

        const int h = 128;
        float half = angleDeg * 0.5f * Mathf.Deg2Rad;
        _cone = MakeAlpha(h * 2, h, (x, y) =>
        {
            float dx = x - h, dy = y;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float ang = Mathf.Atan2(Mathf.Abs(dx), dy); // 0 = straight up
            if (d > h || ang > half) return 0f;
            float a = Mathf.Lerp(0.42f, 0.10f, d / h);             // brighter near you, fading out
            float rim = h - d;                                     // outer arc line
            if (rim < 2.5f) a = Mathf.Max(a, 0.85f * (rim / 2.5f + 0.2f));
            float side = (half - ang) * d;                         // soft side edges
            if (side < 1.5f) a *= Mathf.Clamp01(side / 1.5f);
            return a;
        }, new Vector2(0.5f, 0f));
        return _cone;
    }

    private static bool InRoundRect(float x, float y, int n, float inset, float radius)
    {
        float lo = inset, hi = n - inset;
        if (x < lo || x > hi || y < lo || y > hi) return false;
        float cx = Mathf.Clamp(x, lo + radius, hi - radius), cy = Mathf.Clamp(y, lo + radius, hi - radius);
        return (x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius;
    }

    private static bool IsPip(float x, float y, int n)
    {
        float r = n * 0.085f, a = n * 0.28f, b = n * 0.72f, m = n * 0.5f;
        bool Near(float px, float py) => (x - px) * (x - px) + (y - py) * (y - py) <= r * r;
        return Near(m, m) || Near(a, a) || Near(b, b) || Near(a, b) || Near(b, a);
    }

    /// <summary>White shape, 4x4 supersampled edges.</summary>
    private static Sprite Make(int w, int h, Func<float, float, bool> inside, Vector2 pivot)
        => MakeAlpha(w, h, (x, y) =>
        {
            int hits = 0;
            for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                    if (inside(x - 0.5f + (sx + 0.5f) / 4f, y - 0.5f + (sy + 0.5f) / 4f)) hits++;
            return hits / 16f;
        }, pivot);

    /// <summary>White sprite; alpha(x, y) is sampled at pixel centres.</summary>
    private static Sprite MakeAlpha(int w, int h, Func<float, float, float> alpha, Vector2 pivot)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.hideFlags = HideFlags.HideAndDontSave;
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f)) * 255f));
        tex.SetPixels32(px);
        tex.Apply(false);
        var s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, 100f);
        s.hideFlags = HideFlags.HideAndDontSave;
        return s;
    }
}
