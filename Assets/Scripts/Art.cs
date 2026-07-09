using System.Collections.Generic;
using UnityEngine;

// All sprites are generated at runtime so the project ships with zero texture assets.
public static class Art
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Circle(int size, Color fill, Color rim, float rimFrac = 0.12f)
    {
        string key = $"circle_{size}_{fill}_{rim}_{rimFrac}";
        if (cache.TryGetValue(key, out var cached)) return cached;

        var px = new Color[size * size];
        float r = size * 0.5f - 1f;
        float rimStart = r * (1f - rimFrac);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - size * 0.5f;
                float dy = y + 0.5f - size * 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                var c = Color.Lerp(fill, rim, Mathf.Clamp01(d - rimStart));
                c.a *= Mathf.Clamp01(r - d);
                px[y * size + x] = c;
            }
        }
        return cache[key] = Make(px, size, size);
    }

    // radial falloff, used for glows / shadows / shine
    public static Sprite Soft(int size, Color color)
    {
        string key = $"soft_{size}_{color}";
        if (cache.TryGetValue(key, out var cached)) return cached;

        var px = new Color[size * size];
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r;
                float dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                var c = color;
                c.a *= Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f);
                px[y * size + x] = c;
            }
        }
        return cache[key] = Make(px, size, size);
    }

    public static Sprite RoundedRect(int w, int h, float corner, Color color)
    {
        string key = $"rect_{w}_{h}_{corner}_{color}";
        if (cache.TryGetValue(key, out var cached)) return cached;

        var px = new Color[w * h];
        float hw = w * 0.5f - 1f, hh = h * 0.5f - 1f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - w * 0.5f) - (hw - corner);
                float dy = Mathf.Abs(y + 0.5f - h * 0.5f) - (hh - corner);
                float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude;
                float d = outside + Mathf.Min(Mathf.Max(dx, dy), 0f) - corner;
                var c = color;
                c.a *= Mathf.Clamp01(-d);
                px[y * w + x] = c;
            }
        }
        return cache[key] = Make(px, w, h);
    }

    public static Sprite StarShape(int size, Color color)
    {
        string key = $"star_{size}_{color}";
        if (cache.TryGetValue(key, out var cached)) return cached;

        var poly = new Vector2[10];
        float outer = size * 0.5f - 2f;
        float inner = outer * 0.5f;
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float rad = i % 2 == 0 ? outer : inner;
            poly[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad;
        }

        const int ss = 3; // supersampling
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < ss; sy++)
                    for (int sx = 0; sx < ss; sx++)
                    {
                        var p = new Vector2(
                            x + (sx + 0.5f) / ss - size * 0.5f,
                            y + (sy + 0.5f) / ss - size * 0.5f);
                        if (InsidePoly(p, poly)) hits++;
                    }
                var c = color;
                c.a *= hits / (float)(ss * ss);
                px[y * size + x] = c;
            }
        }
        return cache[key] = Make(px, size, size);
    }

    public static Sprite VGradient(Color top, Color bottom)
    {
        string key = $"grad_{top}_{bottom}";
        if (cache.TryGetValue(key, out var cached)) return cached;

        const int w = 4, h = 256;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            var c = Color.Lerp(bottom, top, y / (float)(h - 1));
            for (int x = 0; x < w; x++)
                px[y * w + x] = c;
        }
        return cache[key] = Make(px, w, h);
    }

    static bool InsidePoly(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }

    static Sprite Make(Color[] px, int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        // 1 world unit = biggest dimension, so localScale maps to world size directly
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(w, h));
    }
}
