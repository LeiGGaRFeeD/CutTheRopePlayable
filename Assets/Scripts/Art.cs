using System.Collections.Generic;
using UnityEngine;

// Every sprite is generated at runtime, so the project ships with zero textures.
public static class Art
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Rect(Color color)
    {
        string key = $"rect_{color}";
        if (cache.TryGetValue(key, out var c)) return c;
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color[16];
        for (int i = 0; i < 16; i++) px[i] = color;
        return cache[key] = Make(tex, px, 4, 4);
    }

    public static Sprite RoundedRect(int w, int h, float corner, Color color)
    {
        string key = $"rr_{w}_{h}_{corner}_{color}";
        if (cache.TryGetValue(key, out var cached)) return cached;

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        float hw = w * 0.5f - 1f, hh = h * 0.5f - 1f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = Mathf.Abs(x + 0.5f - w * 0.5f) - (hw - corner);
            float dy = Mathf.Abs(y + 0.5f - h * 0.5f) - (hh - corner);
            float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude;
            float d = outside + Mathf.Min(Mathf.Max(dx, dy), 0f) - corner;
            var col = color; col.a *= Mathf.Clamp01(-d);
            px[y * w + x] = col;
        }
        return cache[key] = Make(tex, px, w, h);
    }

    public static Sprite Circle(int size, Color color)
    {
        string key = $"circ_{size}_{color}";
        if (cache.TryGetValue(key, out var cached)) return cached;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        float r = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x + 0.5f - size * 0.5f, dy = y + 0.5f - size * 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            var col = color; col.a *= Mathf.Clamp01(r - d);
            px[y * size + x] = col;
        }
        return cache[key] = Make(tex, px, size, size);
    }

    static Sprite Make(Texture2D tex, Color[] px, int w, int h)
    {
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(w, h));
    }
}
