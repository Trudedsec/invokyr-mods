using System;
using UnityEngine;

namespace InvokyrRoomMap;

/// <summary>Small anti-aliased sprites generated at runtime (no asset bundle needed).</summary>
internal static class Icons
{
    internal static Sprite Circle, Ring, Diamond, Triangle, Arrow;

    internal static void Ensure()
    {
        if (Circle != null) return;
        const int n = 48;
        float c = n * 0.5f;

        Circle = Make(n, (x, y) => Dist(x, y, c) <= c - 1.5f);
        Ring = Make(n, (x, y) => { float d = Dist(x, y, c); return d <= c - 1.5f && d >= c - 7f; });
        Diamond = Make(n, (x, y) => Mathf.Abs(x - c) + Mathf.Abs(y - c) <= c - 1.5f);
        // Triangle pointing up (+y)
        Triangle = Make(n, (x, y) => InTri(x, y, n));
        // Chevron arrow pointing up: triangle with a notch cut from the bottom
        Arrow = Make(n, (x, y) => InTri(x, y, n) && !(y < n * 0.40f - Mathf.Abs(x - c) * 0.80f));
    }

    private static float Dist(float x, float y, float c) => Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));

    private static bool InTri(float x, float y, int n)
    {
        float c = n * 0.5f;
        float top = n - 2f, bottom = 2f;
        if (y < bottom || y > top) return false;
        float half = (top - y) / (top - bottom) * (c - 2f);
        return Mathf.Abs(x - c) <= half;
    }

    private static Sprite Make(int n, Func<float, float, bool> inside)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.hideFlags = HideFlags.HideAndDontSave;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                        if (inside(x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f)) hits++;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(hits * 255 / 16));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false);
        var s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        s.hideFlags = HideFlags.HideAndDontSave;
        return s;
    }
}
