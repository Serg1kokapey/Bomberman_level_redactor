using System;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Помічник для складання інтерфейсу (uGUI + TextMeshPro) в одному стилі: панелі, кнопки,
/// повзунки, списки. Використовується редакторськими скриптами, що збирають сцени й префаби UI;
/// результат — звичайні об'єкти Canvas, які далі можна правити руками.
/// Еталонна роздільність — 1920×1080.
/// </summary>
public static class UIBuilder
{
    // ------------------------------------------------------------------
    // Палітра стилю
    // ------------------------------------------------------------------

    public static readonly Color Dim = new Color(0f, 0f, 0f, 0.62f);
    public static readonly Color PanelColor = new Color32(20, 24, 36, 245);
    public static readonly Color PanelLight = new Color32(30, 35, 51, 255);
    public static readonly Color FieldColor = new Color32(14, 17, 26, 255);
    public static readonly Color TextColor = new Color32(240, 242, 248, 255);
    public static readonly Color MutedText = new Color32(138, 147, 168, 255);
    public static readonly Color Accent = new Color32(47, 111, 219, 255);

    public enum Style { Primary, Secondary, Danger, Success }

    static Color Base(Style s) => s switch
    {
        Style.Primary => new Color32(47, 111, 219, 255),
        Style.Danger => new Color32(194, 54, 43, 255),
        Style.Success => new Color32(34, 160, 92, 255),
        _ => new Color32(44, 51, 72, 255)
    };

    public static Sprite Rounded => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    static Sprite Background => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
    static Sprite InputBackground => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");
    static Sprite Knob => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
    static Sprite Checkmark => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
    static Sprite DropdownArrow => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
    static Sprite UIMask => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd");

    static TMP_DefaultControls.Resources TmpResources => new TMP_DefaultControls.Resources
    {
        standard = Rounded, background = Background, inputField = InputBackground,
        knob = Knob, checkmark = Checkmark, dropdown = DropdownArrow, mask = UIMask
    };

    // ------------------------------------------------------------------
    // Основа
    // ------------------------------------------------------------------

    public static Canvas Canvas(string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        ConfigureScaler(go.AddComponent<CanvasScaler>());
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static void ConfigureScaler(CanvasScaler scaler)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    public static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem));
        go.AddComponent<InputSystemUIInputModule>();
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    /// <summary>Розтягнути на всього батька з відступами.</summary>
    public static RectTransform Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    /// <summary>Прив'язати до точки батька (anchor 0..1) з розміром і зсувом.</summary>
    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 offset = default, Vector2? pivot = null)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = offset;
        return rt;
    }

    public static Image Panel(string name, Transform parent, Color color, bool rounded = true)
    {
        RectTransform rt = Rect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        if (rounded)
        {
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
        }
        return img;
    }

    /// <summary>Затемнення на весь екран, що ловить кліки (для модальних вікон).</summary>
    public static Image Overlay(string name, Transform parent)
    {
        Image img = Panel(name, parent, Dim, rounded: false);
        Stretch(img.rectTransform);
        return img;
    }

    public static TextMeshProUGUI Text(string name, Transform parent, string text, float size,
        Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.Left, bool bold = false)
    {
        RectTransform rt = Rect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color ?? TextColor;
        t.alignment = align;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    public static Button Button(string name, Transform parent, string label, Style style = Style.Primary, float fontSize = 26f)
    {
        Image img = Panel(name, parent, Color.white);
        var button = img.gameObject.AddComponent<UnityEngine.UI.Button>();
        StyleButton(button, style);

        TextMeshProUGUI text = Text("Text (TMP)", img.transform, label, fontSize, TextColor, TextAlignmentOptions.Center, bold: true);
        Stretch(text.rectTransform, 10, 4, 10, 4);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return button;
    }

    /// <summary>Кольори кнопки: звичайний / наведення / натиснута / вимкнена.</summary>
    public static void StyleButton(Selectable selectable, Style style)
    {
        if (selectable.targetGraphic is Image img)
        {
            img.color = Color.white;
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
        }
        Color b = Base(style);
        ColorBlock colors = selectable.colors;
        colors.normalColor = b;
        colors.highlightedColor = Color.Lerp(b, Color.white, 0.18f);
        colors.selectedColor = b;
        colors.pressedColor = Color.Lerp(b, Color.black, 0.25f);
        colors.disabledColor = new Color(b.r * 0.5f, b.g * 0.5f, b.b * 0.5f, 0.6f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        selectable.colors = colors;
        selectable.transition = Selectable.Transition.ColorTint;
    }

    public static Slider Slider(string name, Transform parent, float min, float max)
    {
        GameObject go = DefaultControls.CreateSlider(new DefaultControls.Resources
        {
            standard = Rounded, background = Background, knob = Knob
        });
        go.name = name;
        go.transform.SetParent(parent, false);
        var slider = go.GetComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;

        go.transform.Find("Background").GetComponent<Image>().color = FieldColor;
        go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = Accent;
        var handle = go.transform.Find("Handle Slide Area/Handle").GetComponent<Image>();
        handle.color = Color.white;
        ((RectTransform)handle.transform).sizeDelta = new Vector2(28, 0);
        return slider;
    }

    public static TMP_Dropdown Dropdown(string name, Transform parent, params string[] options)
    {
        GameObject go = TMP_DefaultControls.CreateDropdown(TmpResources);
        go.name = name;
        go.transform.SetParent(parent, false);
        var dd = go.GetComponent<TMP_Dropdown>();
        dd.ClearOptions();
        dd.AddOptions(new System.Collections.Generic.List<string>(options));

        go.GetComponent<Image>().color = FieldColor;
        dd.captionText.color = TextColor;
        dd.captionText.fontSize = 22;
        dd.itemText.color = TextColor;
        dd.itemText.fontSize = 22;
        dd.template.GetComponent<Image>().color = PanelLight;
        Toggle item = dd.template.GetComponentInChildren<Toggle>(true);
        ((RectTransform)item.transform).sizeDelta = new Vector2(0, 40);
        item.transform.Find("Item Background").GetComponent<Image>().color = PanelLight;
        ColorBlock c = item.colors;
        c.highlightedColor = new Color(0.55f, 0.65f, 1f);
        item.colors = c;
        dd.template.sizeDelta = new Vector2(0, 240);
        go.transform.Find("Arrow").GetComponent<Image>().color = MutedText;
        return dd;
    }

    public static TMP_InputField Input(string name, Transform parent, string placeholder,
        TMP_InputField.ContentType content = TMP_InputField.ContentType.Standard)
    {
        GameObject go = TMP_DefaultControls.CreateInputField(TmpResources);
        go.name = name;
        go.transform.SetParent(parent, false);
        var input = go.GetComponent<TMP_InputField>();
        input.contentType = content;
        go.GetComponent<Image>().color = FieldColor;
        go.GetComponent<Image>().sprite = Rounded;
        go.GetComponent<Image>().type = Image.Type.Sliced;
        var text = (TMP_Text)input.textComponent;
        text.color = TextColor;
        text.fontSize = 24;
        text.alignment = TextAlignmentOptions.Left;
        var ph = (TMP_Text)input.placeholder;
        ph.text = placeholder;
        ph.fontSize = 24;
        ph.color = MutedText;
        input.caretColor = TextColor;
        input.customCaretColor = true;
        input.selectionColor = new Color(0.3f, 0.5f, 1f, 0.5f);
        return input;
    }

    /// <summary>Вертикальний список із прокруткою; content росте за вмістом.</summary>
    public static ScrollRect ScrollList(string name, Transform parent, out RectTransform content, float spacing = 6f, int padding = 6)
    {
        Image bg = Panel(name, parent, FieldColor);
        var scroll = bg.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        RectTransform viewport = Rect("Viewport", bg.transform);
        Stretch(viewport, 4, 4, 4, 4);
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll.viewport = viewport;

        content = Rect("Content", viewport);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.sizeDelta = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = content;
        return scroll;
    }

    public static VerticalLayoutGroup Column(GameObject go, float spacing, int padding = 0, TextAnchor align = TextAnchor.UpperCenter)
    {
        var l = go.AddComponent<VerticalLayoutGroup>();
        l.spacing = spacing;
        l.padding = new RectOffset(padding, padding, padding, padding);
        l.childAlignment = align;
        l.childControlWidth = true;
        l.childControlHeight = true;
        l.childForceExpandWidth = true;
        l.childForceExpandHeight = false;
        return l;
    }

    public static HorizontalLayoutGroup Row(GameObject go, float spacing, int padding = 0, TextAnchor align = TextAnchor.MiddleLeft)
    {
        var l = go.AddComponent<HorizontalLayoutGroup>();
        l.spacing = spacing;
        l.padding = new RectOffset(padding, padding, padding, padding);
        l.childAlignment = align;
        l.childControlWidth = true;
        l.childControlHeight = true;
        l.childForceExpandWidth = false;
        l.childForceExpandHeight = true;
        return l;
    }

    public static LayoutElement Size(Component c, float prefWidth = -1, float prefHeight = -1, float flexWidth = -1, float flexHeight = -1)
    {
        var le = c.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = prefWidth;
        le.preferredHeight = prefHeight;
        le.flexibleWidth = flexWidth;
        // фіксована висота без явної гнучкості — справді фіксована (інакше рядок з
        // childForceExpandHeight сам стає «гнучким» і забирає вільне місце)
        le.flexibleHeight = flexHeight < 0 && prefHeight > 0 ? 0 : flexHeight;
        if (prefHeight > 0) le.minHeight = prefHeight;
        return le;
    }

    /// <summary>Постійний (видимий в інспекторі) обробник кнопки: target.method().</summary>
    public static void OnClick(Button button, UnityEngine.Object target, string method)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        var action = (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), target, method);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }
}
