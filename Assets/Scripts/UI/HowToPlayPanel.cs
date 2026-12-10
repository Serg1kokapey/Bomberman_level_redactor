using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Вікно «How to play» у головному меню: коротка інструкція з іконками моделей гри.
///   CONTROLS  — клавіші (намальовані «кнопками»);
///   GOAL      — як виграти (вороги → вихід) і таймер;
///   BOMBS     — як працює вибух, ланцюгова реакція;
///   POWER-UPS — п'ять бонусів (зокрема привид і детонатор);
///   MONSTERS  — слайм, черепаха, квітка, літаючий бомбардувальник;
///   TIP       — порада.
/// Вміст будується кодом при першому відкритті; іконки — Resources/Icons (Bomberman → Render Icons).
/// </summary>
public class HowToPlayPanel : MonoBehaviour
{
    [Header("Стиль")]
    public Sprite windowSprite;
    public Sprite cardSprite;
    public Sprite keySprite;
    public Sprite buttonSprite;
    public TMP_FontAsset font;
    public Material fontMaterial;

    public Color headerColor = new Color32(255, 214, 102, 255);
    public Color textColor = new Color32(235, 238, 255, 255);
    public Color keyColor = new Color32(255, 246, 225, 255);
    public Color keyTextColor = new Color32(24, 30, 80, 255);

    public event Action Closed;

    bool built;

    void OnEnable()
    {
        if (!built) Build();
    }

    public void Close()
    {
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    // ==================================================================
    // Вміст
    // ==================================================================

    void Build()
    {
        built = true;
        var window = Rect("Window", transform);
        window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
        window.sizeDelta = new Vector2(1640f, 920f);
        var bg = window.gameObject.AddComponent<Image>();
        bg.sprite = windowSprite; bg.type = Image.Type.Sliced;
        var v = window.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(40, 40, 28, 30); v.spacing = 16f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;

        var title = Text(window, "HOW TO PLAY", 54f, headerColor, TextAlignmentOptions.Center);
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 70f;

        var body = Rect("Body", window);
        body.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        var h = body.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 22f;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = true;

        // --- колонка 1: керування + мета ---
        var col1 = Column(body);
        var controls = Card(col1, "CONTROLS", 1f);
        KeyRow(controls, new[] { "W", "A", "S", "D" }, "Move");
        KeyRow(controls, new[] { "ARROWS" }, "Move (alternative)");
        KeyRow(controls, new[] { "SPACE" }, "Place a bomb");
        KeyRow(controls, new[] { "E" }, "Detonate bombs (with the detonator)");
        KeyRow(controls, new[] { "ESC" }, "Pause / back");

        var goal = Card(col1, "GOAL", 1f);
        Row(goal, new[] { "enemy_slime", "enemy_turtle" }, "Blow up every monster on the level.");
        Row(goal, new[] { "exit" }, "Find the exit portal hidden under a breakable block and step into it.");
        Row(goal, new[] { "clock" }, "Beat the timer — when it runs out, you lose.");

        // --- колонка 2: бомби + бонуси ---
        var col2 = Column(body);
        var bombs = Card(col2, "BOMBS", 0.7f);
        Row(bombs, new[] { "bomb" }, "A bomb explodes about 2.5 s after you place it.");
        Row(bombs, new[] { "fire" }, "Fire spreads in a cross, breaks blocks, sets off other bombs and kills monsters — and you!");

        var powerUps = Card(col2, "POWER-UPS  (hidden in blocks)", 1.3f);
        Row(powerUps, new[] { "powerup_bombs" }, "+1 bomb you can place at once.");
        Row(powerUps, new[] { "powerup_range" }, "+1 fire range.");
        Row(powerUps, new[] { "powerup_speed" }, "Speed boost for 8 seconds.");
        Row(powerUps, new[] { "powerup_ghost" }, "Ghost: walk through walls and blocks for 6 seconds.");
        Row(powerUps, new[] { "powerup_detonator", "powerup_bomb_normal" }, "Detonator: bombs wait for [E]. Your old timed bomb drops nearby — pick it up to switch back.");

        // --- колонка 3: монстри + порада ---
        var col3 = Column(body);
        var monsters = Card(col3, "MONSTERS  (touch = death)", 1.45f);
        Row(monsters, new[] { "enemy_slime" }, "Slime — slow and clumsy, wanders around at random.");
        Row(monsters, new[] { "enemy_turtle" }, "Spiky turtle — wanders, but chases you once you get too close.");
        Row(monsters, new[] { "enemy_flower" }, "Flower — always hunts you down by the shortest way.");
        Row(monsters, new[] { "enemy_flyer", "bomb_enemy" }, "Flying bomber drops purple bombs on a red mark. It can't be destroyed — just run!");
        Row(monsters, new[] { "exit_closed", "exit" }, "The exit stays red and locked while any monster is alive.");

        var tips = Card(col3, "TIP", 0.45f);
        Row(tips, new[] { "bomb" }, "Place a bomb, then hide around a corner — fire only goes in straight lines.");

        // --- кнопка BACK ---
        var footer = Rect("Footer", window);
        footer.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;
        var f = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
        f.childAlignment = TextAnchor.MiddleRight;
        f.childControlWidth = f.childControlHeight = true;
        f.childForceExpandWidth = f.childForceExpandHeight = false;
        var back = Rect("Back_button", footer);
        var backImg = back.gameObject.AddComponent<Image>();
        backImg.sprite = buttonSprite; backImg.type = Image.Type.Sliced;
        var le = back.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 260f; le.preferredHeight = 72f;
        var button = back.gameObject.AddComponent<Button>();
        button.targetGraphic = backImg;
        button.onClick.AddListener(Close);
        AudioManager.HookButton(button);
        var label = Text(back, "BACK", 32f, Color.white, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
    }

    RectTransform Column(RectTransform parent)
    {
        var col = Rect("Column", parent);
        var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 18f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        return col;
    }

    RectTransform Card(RectTransform parent, string header, float weight)
    {
        var card = Rect(header, parent);
        var img = card.gameObject.AddComponent<Image>();
        img.sprite = cardSprite; img.type = Image.Type.Sliced;
        card.gameObject.AddComponent<LayoutElement>().flexibleHeight = weight;
        var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(20, 18, 14, 14); v.spacing = 8f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        var title = Text(card, header, 25f, headerColor, TextAlignmentOptions.MidlineLeft);
        title.characterSpacing = 3f;
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
        return card;
    }

    void Row(RectTransform card, string[] icons, string text)
    {
        RectTransform row = RowBase(card, 76f);
        var iconBox = Rect("Icons", row);
        var ih = iconBox.gameObject.AddComponent<HorizontalLayoutGroup>();
        ih.spacing = -14f; ih.childAlignment = TextAnchor.MiddleCenter;
        ih.childControlWidth = ih.childControlHeight = true;
        ih.childForceExpandWidth = ih.childForceExpandHeight = false;
        var boxLe = iconBox.gameObject.AddComponent<LayoutElement>();
        boxLe.preferredWidth = 120f; boxLe.minWidth = 120f;
        foreach (string name in icons)
        {
            var img = Rect(name, iconBox).gameObject.AddComponent<Image>();
            img.sprite = Resources.Load<Sprite>("Icons/" + name);
            img.preserveAspect = true; img.raycastTarget = false;
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.preferredHeight = icons.Length > 1 ? 66f : 76f;
        }
        Body(row, text);
    }

    void KeyRow(RectTransform card, string[] keys, string text)
    {
        RectTransform row = RowBase(card, 52f);
        var keyBox = Rect("Keys", row);
        var kh = keyBox.gameObject.AddComponent<HorizontalLayoutGroup>();
        kh.spacing = 6f; kh.childAlignment = TextAnchor.MiddleLeft;
        kh.childControlWidth = kh.childControlHeight = true;
        kh.childForceExpandWidth = kh.childForceExpandHeight = false;
        var boxLe = keyBox.gameObject.AddComponent<LayoutElement>();
        boxLe.preferredWidth = 220f; boxLe.minWidth = 220f;
        foreach (string key in keys)
        {
            var cap = Rect(key, keyBox);
            var img = cap.gameObject.AddComponent<Image>();
            img.sprite = keySprite; img.type = Image.Type.Sliced; img.color = keyColor;
            var le = cap.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 46f; le.preferredWidth = key.Length == 1 ? 46f : 34f + key.Length * 15f;
            var t = Text(cap, key, key.Length == 1 ? 26f : 20f, keyTextColor, TextAlignmentOptions.Center);
            t.fontSharedMaterial = font != null ? font.material : t.fontSharedMaterial; // без обводки — на світлій клавіші
            Stretch(t.rectTransform);
        }
        Body(row, text);
    }

    RectTransform RowBase(RectTransform card, float height)
    {
        var row = Rect("Row", card);
        row.gameObject.AddComponent<LayoutElement>().minHeight = height;
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 14f; h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        return row;
    }

    void Body(RectTransform row, string text)
    {
        var t = Text(row, text, 21f, textColor, TextAlignmentOptions.MidlineLeft);
        t.textWrappingMode = TextWrappingModes.Normal;
        t.lineSpacing = -4f;
        t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    TextMeshProUGUI Text(RectTransform parent, string text, float size, Color color, TextAlignmentOptions align)
    {
        var t = Rect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        if (fontMaterial != null) t.fontSharedMaterial = fontMaterial;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
