using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Прості іконки, намальовані кодом: кружечки для об'єктів (гравець, вороги, вихід) і хрестик гумки.
/// Кешуються, тож створюються один раз.
/// </summary>
public static class IconFactory
{
    const int Size = 64;
    static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

    /// <summary>Скидання на початку кожного запуску гри: у проєкті вимкнено Domain Reload, тож статичні поля
    /// інакше переживають вихід із Play mode разом із посиланнями на вже знищені об'єкти.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => cache.Clear();

    /// <summary>Кружок кольору color з темною обвідкою і світлим відблиском.</summary>
    public static Texture2D Disc(Color color)
    {
        string key = "disc_" + ColorUtility.ToHtmlStringRGBA(color);
        if (cache.TryGetValue(key, out Texture2D t) && t != null) return t;

        t = NewTexture();
        float c = (Size - 1) * 0.5f, r = Size * 0.4f;
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
            Color px = Color.clear;
            if (d <= r)
            {
                px = d > r - 3f ? new Color(0.08f, 0.08f, 0.1f) : color;
                float highlight = Vector2.Distance(new Vector2(x, y), new Vector2(c - r * 0.35f, c + r * 0.35f));
                if (highlight < r * 0.25f) px = Color.Lerp(px, Color.white, 0.45f);
            }
            px.a = Mathf.Clamp01(r - d + 1f);
            t.SetPixel(x, y, px);
        }
        t.Apply();
        cache[key] = t;
        return t;
    }

    /// <summary>Двері виходу: зелений квадрат з темним арковим прорізом.</summary>
    public static Texture2D ExitDoor()
    {
        if (cache.TryGetValue("exit", out Texture2D t) && t != null) return t;

        t = NewTexture();
        var green = new Color(0.24f, 0.86f, 0.47f);
        var dark = new Color(0.1f, 0.12f, 0.16f);
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            bool plate = x >= 8 && x < Size - 8 && y >= 6 && y < Size - 6;
            bool border = plate && (x < 11 || x >= Size - 11 || y < 9 || y >= Size - 9);
            bool doorBody = x >= 23 && x <= 40 && y >= 9 && y <= 38;
            bool doorArch = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 38f)) <= 9f && y > 38;
            Color px = !plate ? Color.clear : border ? Color.Lerp(green, Color.black, 0.35f) : green;
            if (doorBody || doorArch) px = dark;
            t.SetPixel(x, y, px);
        }
        t.Apply();
        cache["exit"] = t;
        return t;
    }

    /// <summary>Червоний хрестик (гумка).</summary>
    public static Texture2D Cross()
    {
        if (cache.TryGetValue("cross", out Texture2D t) && t != null) return t;

        t = NewTexture();
        var red = new Color(0.95f, 0.3f, 0.3f);
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float d1 = Mathf.Abs(x - y) / 1.414f, d2 = Mathf.Abs(x + y - (Size - 1)) / 1.414f;
            bool inside = x > 10 && x < Size - 10 && y > 10 && y < Size - 10;
            float d = Mathf.Min(d1, d2);
            Color px = inside && d < 5f ? red : Color.clear;
            px.a = inside ? Mathf.Clamp01(5f - d) : 0f;
            t.SetPixel(x, y, px);
        }
        t.Apply();
        cache["cross"] = t;
        return t;
    }

    static Texture2D NewTexture() => new Texture2D(Size, Size, TextureFormat.RGBA32, false)
    {
        filterMode = FilterMode.Bilinear,
        wrapMode = TextureWrapMode.Clamp
    };
}
