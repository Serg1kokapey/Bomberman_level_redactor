using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Переводить увесь інтерфейс (три сцени + префаби UI) у ретро-консольний стиль зі скіна
/// Assets/UI/Skin: глянцеві кнопки, вікна з рамкою, темні поля, жирний шрифт з обводкою,
/// заголовки з градієнтом. Роль елемента визначається так, як його збудував UIBuilder
/// (колір кнопки, ім'я об'єкта, колір фону). Меню: Bomberman → Apply Retro UI Style.
/// </summary>
public static class RetroUIStyler
{
    static readonly string[] Scenes =
    {
        "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Game.unity", "Assets/Scenes/LevelEditor.unity"
    };

    static Sprite buttonOrange, buttonBlue, buttonRed, buttonGreen, buttonPurple, panel, field, listItem, slotFrame, knob;
    static TMP_FontAsset font;
    static Material outlineMat, titleMat;

    static readonly Color Navy = new Color32(18, 26, 72, 255);
    static readonly Color DimNavy = new Color(0.03f, 0.05f, 0.16f, 0.62f);
    static readonly Color Cream = new Color32(255, 233, 168, 255);
    static readonly VertexGradient TitleGradient = new VertexGradient(
        new Color32(255, 236, 90, 255), new Color32(255, 236, 90, 255),
        new Color32(255, 138, 30, 255), new Color32(255, 138, 30, 255));

    [MenuItem("Bomberman/Apply Retro UI Style")]
    public static string ApplyAll()
    {
        if (!LoadSkin()) return "skin missing";
        var log = new List<string>();

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            int n = StyleHierarchy(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            log.Add($"{System.IO.Path.GetFileNameWithoutExtension(path)}:{n}");
        }

        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int n = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<Canvas>(true) != null) n += StyleHierarchy(root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.Add($"{System.IO.Path.GetFileNameWithoutExtension(path)}:{n}");
        }
        AssetDatabase.SaveAssets();
        return string.Join(", ", log);
    }

    static bool LoadSkin()
    {
        Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{UISkinGenerator.SkinFolder}/{n}.png");
        buttonOrange = S("button_orange"); buttonBlue = S("button_blue"); buttonRed = S("button_red"); buttonGreen = S("button_green");
        buttonPurple = S("button_purple");
        panel = S("panel"); field = S("field"); listItem = S("list_item"); slotFrame = S("slot_frame"); knob = S("knob");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UISkinGenerator.FontAssetPath);
        outlineMat = AssetDatabase.LoadAssetAtPath<Material>(UISkinGenerator.OutlinePresetPath);
        titleMat = AssetDatabase.LoadAssetAtPath<Material>(UISkinGenerator.TitlePresetPath);
        bool ok = buttonOrange != null && panel != null && field != null && font != null && outlineMat != null;
        if (!ok) Debug.LogError("RetroUIStyler: спершу запустіть Bomberman → Generate UI Skin.");
        return ok;
    }

    static int StyleHierarchy(GameObject root)
    {
        int count = 0;
        foreach (Image img in root.GetComponentsInChildren<Image>(true)) if (StyleImage(img)) count++;
        foreach (Slider s in root.GetComponentsInChildren<Slider>(true)) { StyleSlider(s); count++; }
        foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true)) { StyleText(t); count++; }
        return count;
    }

    // ------------------------------------------------------------------
    // Картинки й кнопки
    // ------------------------------------------------------------------

    static bool StyleImage(Image img)
    {
        GameObject go = img.gameObject;
        if (go.GetComponentInParent<TMP_Dropdown>(true) is TMP_Dropdown dd && dd.template != null && img.transform.IsChildOf(dd.template))
        {
            // випадний список
            if (img.transform == dd.template) SetSliced(img, field, Color.white);
            else if (go.name == "Item Background") { img.sprite = null; img.color = new Color32(36, 52, 128, 255); }
            return true;
        }

        if (go.GetComponent<Slider>() != null || img.GetComponentInParent<Slider>(true) != null) return false; // повзунки окремо

        // рядок списку рівнів: колір задає LevelListItem
        if (go.TryGetComponent(out LevelListItem item))
        {
            SetSliced(img, listItem, Color.white);
            item.normalColor = new Color32(52, 76, 170, 255);
            item.selectedColor = new Color32(255, 170, 40, 255);
            SetTint(go.GetComponent<Button>(), Color.white, new Color(0.88f, 0.92f, 1f));
            return true;
        }

        // комірка палітри
        if (go.name == "Body" && go.transform.parent != null && go.transform.parent.GetComponent<PaletteItem>() != null)
        {
            SetSliced(img, listItem, Color.white);
            var b = go.transform.parent.GetComponent<Button>();
            ColorBlock c = b.colors;
            c.normalColor = new Color32(48, 68, 150, 255);
            c.highlightedColor = new Color32(70, 98, 196, 255);
            c.pressedColor = new Color32(32, 46, 110, 255);
            c.selectedColor = c.normalColor;
            b.colors = c;
            return true;
        }
        if (go.name == "SelectedFrame") { SetSliced(img, slotFrame, Color.white); return true; }

        // кнопки (крім комірок палітри й рядків списку — їх оброблено вище)
        if (go.TryGetComponent(out Button button) && button.targetGraphic == img)
        {
            Sprite sprite = ButtonSprite(button);
            SetSliced(img, sprite, Color.white);
            SetTint(button, new Color(0.93f, 0.93f, 0.93f), Color.white);
            // висота, яку кнопка матиме в грі: з LayoutElement (у редакторі розкладка ще не порахована)
            var layout = img.GetComponent<LayoutElement>();
            float height = layout != null && layout.preferredHeight > 0f ? layout.preferredHeight
                : ((RectTransform)img.transform).rect.height;
            img.pixelsPerUnitMultiplier = height > 1f ? Mathf.Clamp(72f / height, 1f, 2.4f) : 1.4f;
            return true;
        }

        // поля вводу й випадні списки — темна вставка
        if (go.GetComponent<TMP_InputField>() != null || go.GetComponent<TMP_Dropdown>() != null)
        {
            SetSliced(img, field, Color.white);
            return true;
        }

        string n = go.name;
        Color col = img.color;

        // затемнення під вікнами
        if (img.sprite == null && col.a > 0.4f && col.a < 0.9f && col.r < 0.05f && col.g < 0.05f && col.b < 0.12f)
        {
            img.color = DimNavy;
            return true;
        }
        if (n == "Shade") { img.color = new Color(0.04f, 0.07f, 0.2f, 0.55f); return true; }
        if (n == "Top_bar" || n == "Status_bar") { img.sprite = null; img.color = n == "Top_bar" ? (Color)new Color32(26, 38, 104, 255) : Navy; return true; }

        // вікна й бічні панелі
        if (n == "Window" || n.EndsWith("_panel") && go.GetComponent<VerticalLayoutGroup>() != null)
        {
            SetSliced(img, panel, Color.white);
            img.pixelsPerUnitMultiplier = 1f;
            return true;
        }

        // сповіщення
        if (go.GetComponent<Toast>() != null) { SetSliced(img, buttonBlue, Color.white); return true; }

        // темні вставки (прев'ю, статистика, списки)
        if (img.sprite != null && col.a > 0.9f && col.r < 0.1f && col.g < 0.1f && col.b < 0.15f)
        {
            SetSliced(img, field, Color.white);
            return true;
        }
        if (n == "Palette" && col.a < 0.01f) return false; // прозорий фон палітри
        return false;
    }

    /// <summary>Яка кнопка: за кольором, що його поставив UIBuilder (Primary/Secondary/Danger/Success).</summary>
    static Sprite ButtonSprite(Button b)
    {
        // кнопки з особливою роллю — свій колір незалежно від стилю UIBuilder
        switch (b.name)
        {
            case "Save_button": return buttonGreen;
            case "Undo_button":
            case "Redo_button": return buttonPurple != null ? buttonPurple : buttonBlue;
            case "TestPlay_button": return buttonOrange;
            case "Menu_button": return buttonRed;
        }
        if (b.name == "Play_button" && b.transform.parent != null && b.transform.parent.name == "Column") return buttonOrange;
        if (b.name == "Exit_button" && b.transform.parent != null && b.transform.parent.name == "Column") return buttonRed;

        Color c = b.colors.normalColor;
        if (c.r > 0.6f && c.g < 0.35f) return buttonRed;                       // Danger
        if (c.g > 0.5f && c.r < 0.3f) return buttonGreen;                      // Success
        if (c.b > 0.7f && c.r < 0.3f) return buttonOrange;                     // Primary (був синій)
        if (c.r > 0.9f && c.g > 0.5f && c.b < 0.3f) return buttonOrange;        // вже помаранчева
        return buttonBlue;                                                     // Secondary
    }

    static void StyleSlider(Slider s)
    {
        Transform t = s.transform;
        if (t.Find("Background") is Transform bg) SetSliced(bg.GetComponent<Image>(), field, Color.white);
        if (t.Find("Fill Area/Fill") is Transform fill)
        {
            SetSliced(fill.GetComponent<Image>(), buttonOrange, Color.white);
            fill.GetComponent<Image>().pixelsPerUnitMultiplier = 2.4f;
        }
        if (t.Find("Handle Slide Area/Handle") is Transform handle)
        {
            var img = handle.GetComponent<Image>();
            img.sprite = knob;
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.preserveAspect = true;
            ((RectTransform)handle).sizeDelta = new Vector2(40, 0);
        }
        SetTint(s, new Color(0.95f, 0.95f, 0.95f), Color.white);
    }

    static void SetSliced(Image img, Sprite sprite, Color color)
    {
        if (img == null || sprite == null) return;
        img.sprite = sprite;
        img.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        EditorUtility.SetDirty(img);
    }

    static void SetTint(Selectable s, Color normal, Color highlighted)
    {
        if (s == null) return;
        ColorBlock c = s.colors;
        c.normalColor = normal;
        c.highlightedColor = highlighted;
        c.selectedColor = normal;
        c.pressedColor = new Color(0.75f, 0.75f, 0.78f);
        c.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.65f);
        c.colorMultiplier = 1f;
        s.colors = c;
        s.transition = Selectable.Transition.ColorTint;
        EditorUtility.SetDirty(s);
    }

    // ------------------------------------------------------------------
    // Текст
    // ------------------------------------------------------------------

    static void StyleText(TMP_Text t)
    {
        t.font = font;
        t.fontStyle = FontStyles.Normal; // Roboto Black і так жирний
        bool inButton = t.GetComponentInParent<Button>(true) != null && t.GetComponentInParent<LevelListItem>(true) == null
                        && t.GetComponentInParent<PaletteItem>(true) == null;
        bool inDropdown = t.GetComponentInParent<TMP_Dropdown>(true) != null || t.GetComponentInParent<TMP_InputField>(true) != null;

        if (t.fontSize >= 46f && !inButton)
        {
            // заголовок: градієнт, товста обводка, тінь
            t.fontSharedMaterial = titleMat;
            t.enableVertexGradient = true;
            t.colorGradient = TitleGradient;
            t.color = Color.white;
            t.characterSpacing = 2f;
        }
        else if (inButton)
        {
            t.fontSharedMaterial = outlineMat;
            t.enableVertexGradient = false;
            t.color = Color.white;
            t.enableAutoSizing = true;
            t.fontSizeMax = Mathf.Max(t.fontSizeMax, t.fontSize);
            t.fontSizeMin = 12f;
            t.characterSpacing = 1f;
        }
        else if (inDropdown)
        {
            t.fontSharedMaterial = font.material;
            t.enableVertexGradient = false;
        }
        else
        {
            // підзаголовки (раніше сірі жирні) — кремові з обводкою; решта тексту — без обводки
            bool header = t.color.r < 0.6f && t.color.g < 0.65f && t.color.b < 0.75f && t.color.b > t.color.r;
            t.enableVertexGradient = false;
            if (header)
            {
                t.fontSharedMaterial = outlineMat;
                t.color = Cream;
            }
            else
            {
                t.fontSharedMaterial = t.GetComponentInParent<LevelListItem>(true) != null || t.GetComponentInParent<PaletteItem>(true) != null
                    ? outlineMat : font.material;
            }
        }
        EditorUtility.SetDirty(t);
    }
}
