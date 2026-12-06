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
