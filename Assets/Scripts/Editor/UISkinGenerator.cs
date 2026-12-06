using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Малює спрайти інтерфейсу в ретро-консольному стилі й готує шрифт:
///   Assets/UI/Skin/*.png    — кнопки, вікна, поля, повзунки (9-slice, з рамками);
///   Assets/UI/Fonts/        — Roboto Black (Apache 2.0) як TMP-шрифт + пресети з обводкою.
/// Запуск: меню Bomberman → Generate UI Skin. Будь-який PNG у Skin можна замінити своїм
/// файлом з тією ж назвою — посилання в сценах збережуться.
/// </summary>
public static class UISkinGenerator
{
    public const string SkinFolder = "Assets/UI/Skin";
    public const string FontFolder = "Assets/UI/Fonts";
    public const string FontAssetPath = FontFolder + "/RobotoBlack SDF.asset";
    public const string OutlinePresetPath = FontFolder + "/RobotoBlack Outline.mat";
    public const string TitlePresetPath = FontFolder + "/RobotoBlack Title.mat";

    static readonly Color Ink = new Color32(22, 27, 61, 255);   // темна обводка всього UI

    [MenuItem("Bomberman/Generate UI Skin")]
    public static void GenerateAll()
    {
        Directory.CreateDirectory(SkinFolder);

        Save("button_orange", Button(new Color32(255, 150, 34, 255)), 32);
        Save("button_blue", Button(new Color32(58, 110, 224, 255)), 32);
        Save("button_red", Button(new Color32(226, 58, 52, 255)), 32);
        Save("button_green", Button(new Color32(46, 184, 92, 255)), 32);
        Save("panel", Panel(), 44);
        Save("field", Field(), 18);
        Save("list_item", ListItem(), 20);
        Save("slot_frame", SlotFrame(), 22);
        Save("knob", Knob(), 0);

        BuildFont();
        AssetDatabase.SaveAssets();
        Debug.Log("UISkinGenerator: скін інтерфейсу згенеровано.");
    }

    // ==================================================================
    // Спрайти
    // ==================================================================

    /// <summary>Глянцева «пухка» кнопка: обводка, градієнт, нижня грань, відблиск зверху.</summary>
    static Color[] Button(Color baseColor)
    {
        const int s = 96;
        var px = new Color[s * s];
        Color top = Color.Lerp(baseColor, Color.white, 0.28f), bottom = Color.Lerp(baseColor, Color.black, 0.18f);
        Color edge = Color.Lerp(baseColor, Color.black, 0.45f);
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float d = RoundRect(x, y, s, s, 26f);       // < 0 — всередині
            if (d > 0.5f) { px[y * s + x] = Color.clear; continue; }

            Color c;
            if (d > -4f) c = Ink;                                        // обводка
            else if (y < 13) c = edge;                                   // нижня грань (об'єм)
            else c = Color.Lerp(bottom, top, (y - 13f) / (s - 17f));     // тіло

            // відблиск: заокруглена смуга у верхній половині, з відступом від країв
            const int gx0 = 12, gx1 = s - 12, gy1 = s - 10;
            int gy0 = (int)(s * 0.54f);
            if (x >= gx0 && x < gx1 && y >= gy0 && y < gy1 &&
                RoundRect(x - gx0, y - gy0, gx1 - gx0, gy1 - gy0, 13f) < 0f)
                c = Color.Lerp(c, Color.white, 0.16f + 0.2f * (y - gy0) / (float)(gy1 - gy0));

            // світла лінія під обводкою зверху
            if (d <= -4f && d > -6.5f && y > s * 0.5f) c = Color.Lerp(c, Color.white, 0.35f);

            c.a = Mathf.Clamp01(0.5f - d);
            px[y * s + x] = c;
        }
        return px;
    }

    /// <summary>Вікно: темна обводка, кремово-жовта рамка, темно-синє тіло з градієнтом.</summary>
    static Color[] Panel()
    {
        const int s = 128;
        var px = new Color[s * s];
        Color frameTop = new Color32(255, 236, 160, 255), frameBottom = new Color32(236, 176, 74, 255);
        Color bodyTop = new Color32(44, 62, 150, 250), bodyBottom = new Color32(24, 34, 94, 250);
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float d = RoundRect(x, y, s, s, 30f);
            if (d > 0.5f) { px[y * s + x] = Color.clear; continue; }
            float t = y / (float)(s - 1);
            Color c;
            if (d > -5f) c = Ink;
            else if (d > -14f) c = Color.Lerp(frameBottom, frameTop, t);
            else if (d > -17f) c = Ink;
            else c = Color.Lerp(bodyBottom, bodyTop, t);
            if (d <= -5f && d > -7f) c = Color.Lerp(c, Color.white, 0.4f); // блік на рамці
            c.a = d > -17f ? Mathf.Clamp01(0.5f - d) : c.a;
            px[y * s + x] = c;
        }
        return px;
    }

    /// <summary>Поле (вставка в панель): темне, з внутрішньою тінню зверху і світлою лінією знизу.</summary>
    static Color[] Field()
    {
        const int s = 64;
        var px = new Color[s * s];
        Color body = new Color32(14, 21, 58, 255);
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float d = RoundRect(x, y, s, s, 12f);
            if (d > 0.5f) { px[y * s + x] = Color.clear; continue; }
            Color c = d > -3f ? Ink : body;
            if (d <= -3f && y > s - 10) c = Color.Lerp(c, Color.black, (y - (s - 10)) / 10f * 0.5f); // тінь зверху
            if (d <= -3f && d > -5f && y < s / 2) c = Color.Lerp(c, new Color32(80, 110, 210, 255), 0.5f); // світла лінія знизу
            c.a = Mathf.Clamp01(0.5f - d);
            px[y * s + x] = c;
        }
        return px;
    }

    /// <summary>Рядок списку / комірка палітри: світла заготовка, яку фарбує Image.color.</summary>
    static Color[] ListItem()
    {
        const int s = 64;
        var px = new Color[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float d = RoundRect(x, y, s, s, 14f);
            if (d > 0.5f) { px[y * s + x] = Color.clear; continue; }
            Color c = d > -3f ? Ink : Color.Lerp(new Color(0.78f, 0.8f, 0.86f), Color.white, y / (float)s);
            if (d <= -3f && d > -5f && y > s / 2) c = Color.white;
            c.a = Mathf.Clamp01(0.5f - d);
            px[y * s + x] = c;
        }
        return px;
    }

    /// <summary>Рамка вибраного пункту палітри: жовте кільце з прозорою серединою.</summary>
    static Color[] SlotFrame()
    {
        const int s = 64;
        var px = new Color[s * s];
        Color yellow = new Color32(255, 214, 64, 255);
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float d = RoundRect(x, y, s, s, 16f);
            Color c = Color.clear;
            if (d <= 0.5f && d > -9f)
            {
                c = d > -2.5f || d < -7f ? Ink : yellow;
                c.a = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + 9.5f);
            }
            px[y * s + x] = c;
        }
        return px;
    }

    /// <summary>Кругла ручка повзунка з відблиском.</summary>
    static Color[] Knob()
    {
        const int s = 64;
        var px = new Color[s * s];
        Vector2 center = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), center) - s * 0.46f;
            if (d > 0.5f) { px[y * s + x] = Color.clear; continue; }
            Color c = d > -4f ? Ink : Color.Lerp(new Color32(255, 196, 70, 255), new Color32(255, 246, 200, 255), y / (float)s);
            if (Vector2.Distance(new Vector2(x, y), center + new Vector2(-8, 9)) < 8f) c = Color.Lerp(c, Color.white, 0.6f);
            c.a = Mathf.Clamp01(0.5f - d);
            px[y * s + x] = c;
        }
        return px;
    }

    /// <summary>Відстань до краю заокругленого прямокутника (від'ємна — всередині).</summary>
    static float RoundRect(float x, float y, int w, int h, float radius, float inset = 0f)
    {
        float hx = w * 0.5f - inset, hy = h * 0.5f - inset;
        float px = Mathf.Abs(x + 0.5f - w * 0.5f) - (hx - radius);
        float py = Mathf.Abs(y + 0.5f - h * 0.5f) - (hy - radius);
        float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
        return outside + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
    }

    static void Save(string name, Color[] pixels, int border)
    {
        int size = (int)Mathf.Sqrt(pixels.Length);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        string path = $"{SkinFolder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.spriteBorder = new Vector4(border, border, border, border);
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    // ==================================================================
    // Шрифт
    // ==================================================================

    static void BuildFont()
    {
        Directory.CreateDirectory(FontFolder);
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontFolder + "/Roboto-Black.ttf");
        if (font == null)
        {
            Debug.LogError("UISkinGenerator: немає " + FontFolder + "/Roboto-Black.ttf.");
            return;
        }

        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (fontAsset == null)
        {
            fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            fontAsset.name = "RobotoBlack SDF";
            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);
            fontAsset.atlasTextures[0].name = "RobotoBlack SDF Atlas";
            fontAsset.material.name = "RobotoBlack SDF Material";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            // латиниця й кирилиця одразу в атлас, решта — динамічно
            fontAsset.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~«»—–…·×" +
                                       "АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя’");
            EditorUtility.SetDirty(fontAsset);
        }

        Preset(fontAsset, OutlinePresetPath, outline: 0.2f, underlayOffset: -0.9f);
        Preset(fontAsset, TitlePresetPath, outline: 0.3f, underlayOffset: -1.4f);
    }

    static void Preset(TMP_FontAsset fontAsset, string path, float outline, float underlayOffset)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(fontAsset.material);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = fontAsset.material.shader;
        mat.SetTexture("_MainTex", fontAsset.atlasTexture);
        mat.EnableKeyword("OUTLINE_ON");
        mat.SetFloat("_OutlineWidth", outline);
        mat.SetColor("_OutlineColor", Ink);
        mat.SetFloat("_FaceDilate", outline * 0.5f);
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0.1f, 0.55f));
        mat.SetFloat("_UnderlayOffsetX", 0.3f);
        mat.SetFloat("_UnderlayOffsetY", underlayOffset);
        mat.SetFloat("_UnderlaySoftness", 0.15f);
        EditorUtility.SetDirty(mat);
    }
}
