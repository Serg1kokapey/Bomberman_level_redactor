using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Мініатюра рівня для меню вибору й завантаження: кожна клітинка — зменшена текстура її блока
/// (тож і власні блоки гравця видно на прев'ю), гравець/вороги/вихід — кольорові позначки.
/// </summary>
public static class LevelPreview
{
    static readonly Color32 SpawnColor = new Color32(70, 140, 255, 255);
    static readonly Color32 WanderColor = new Color32(235, 60, 110, 255);
    static readonly Color32 ChaserColor = new Color32(255, 150, 30, 255);
    static readonly Color32 SpikyColor = new Color32(60, 110, 255, 255);
    static readonly Color32 ExitColor = new Color32(60, 220, 120, 255);

    static readonly Dictionary<string, Color32[]> thumbnails = new Dictionary<string, Color32[]>();

    /// <summary>Скидання на початку кожного запуску гри: у проєкті вимкнено Domain Reload, тож статичні поля
    /// інакше переживають вихід із Play mode разом із посиланнями на вже знищені об'єкти.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => thumbnails.Clear();

    /// <summary>Розібрати JSON рівня (null — якщо JSON зіпсований або рівень некоректний).</summary>
    public static LevelData Parse(string json) => Parse(json, out _);

    /// <summary>Розібрати й перевірити JSON рівня; error — причина, якщо повернуто null.</summary>
    public static LevelData Parse(string json, out string error)
    {
        try
        {
            LevelData data = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<LevelData>(json);
            error = data == null ? "Файл порожній." : data.Validate();
            return error == null ? data : null;
        }
        catch (System.Exception e)
        {
            error = "Некоректний JSON: " + e.Message;
            return null;
        }
    }

    /// <summary>Намалювати мініатюру: cellPixels пікселів на клітинку.</summary>
    public static Texture2D Render(LevelData data, int cellPixels = 12)
    {
        int w = data.Width, h = data.Height;
        var pixels = new Color32[w * cellPixels * h * cellPixels];
        int stride = w * cellPixels;

        string floorA = data.floor != null && data.floor.Length > 0 ? data.floor[0] : null;
        string floorB = data.floor != null && data.floor.Length > 1 ? data.floor[1] : floorA;

        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            Blit(pixels, stride, x, y, cellPixels, Thumbnail(BlockCategory.Floor, (x + y) % 2 == 0 ? floorA : floorB, cellPixels));

            char c = data.GetChar(x, y);
            if (c == '.' || c == ' ') continue;
            LevelData.LegendEntry e = data.Find(c);
            if (e == null) continue;

            switch (e.type)
            {
                case LevelData.Types.Wall:
                    Blit(pixels, stride, x, y, cellPixels, Thumbnail(BlockCategory.Wall, e.material, cellPixels));
                    break;
                case LevelData.Types.Breakable:
                    Blit(pixels, stride, x, y, cellPixels, Thumbnail(BlockCategory.Breakable, e.material, cellPixels));
                    break;
                case LevelData.Types.Exit:
                    if (!string.IsNullOrEmpty(e.material))
                        Blit(pixels, stride, x, y, cellPixels, Thumbnail(BlockCategory.Breakable, e.material, cellPixels));
                    Dot(pixels, stride, x, y, cellPixels, ExitColor, 0.22f);
                    break;
                case LevelData.Types.Spawn:
                    Dot(pixels, stride, x, y, cellPixels, SpawnColor, 0.36f);
                    break;
                case LevelData.Types.Enemy:
                    Dot(pixels, stride, x, y, cellPixels,
                        EnemyTypes.Normalize(e.enemy) switch { EnemyTypes.Chaser => ChaserColor, EnemyTypes.Spiky => SpikyColor, _ => WanderColor }, 0.36f);
                    break;
            }
        }

        var tex = new Texture2D(w * cellPixels, h * cellPixels, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "LevelPreview"
        };
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    static void Blit(Color32[] pixels, int stride, int cx, int cy, int size, Color32[] src)
    {
        for (int py = 0; py < size; py++)
        for (int px = 0; px < size; px++)
            pixels[(cy * size + py) * stride + cx * size + px] = src[py * size + px];
    }

    static void Dot(Color32[] pixels, int stride, int cx, int cy, int size, Color32 color, float radius)
    {
        float r = radius * size, center = (size - 1) * 0.5f;
        for (int py = 0; py < size; py++)
        for (int px = 0; px < size; px++)
        {
            float d = Mathf.Sqrt((px - center) * (px - center) + (py - center) * (py - center));
            if (d > r + 0.5f) continue;
            int i = (cy * size + py) * stride + cx * size + px;
            pixels[i] = d > r - 0.8f ? new Color32(20, 20, 26, 255) : color; // темна обвідка
        }
    }

    /// <summary>Текстура блока, зменшена до size×size (кешується).</summary>
    static Color32[] Thumbnail(BlockCategory category, string id, int size)
    {
        BlockLibrary.Block block = BlockLibrary.Find(category, id) ?? BlockLibrary.Default(category);
        string key = $"{category}/{(block != null ? block.Id : "-")}/{size}";
        if (thumbnails.TryGetValue(key, out Color32[] cached)) return cached;

        var result = new Color32[size * size];
        if (block == null || block.Texture == null)
        {
            Color32 fallback = category == BlockCategory.Wall ? new Color32(90, 90, 100, 255)
                : category == BlockCategory.Breakable ? new Color32(170, 120, 70, 255)
                : new Color32(70, 120, 60, 255);
            for (int i = 0; i < result.Length; i++) result[i] = fallback;
        }
        else
        {
            RenderTexture rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(block.Texture, rt);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            var small = new Texture2D(size, size, TextureFormat.RGBA32, false);
            small.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            small.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            result = small.GetPixels32();
            Object.Destroy(small);
        }

        thumbnails[key] = result;
        return result;
    }

    /// <summary>Скинути кеш мініатюр (після BlockLibrary.Reload).</summary>
    public static void ClearCache() => thumbnails.Clear();
}
