using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Наочна статистика рівня в правій панелі редактора замість суцільного тексту:
///   [слайм] 3   [черепаха] 2   [квітка] 1
///   [гравець] 1 [вихід] OK
///   [ PATH OK        UNDO 3 · REDO 0 ]  (зелена/червона смуга: чи можна дійти до всіх клітинок + історія змін)
/// Будується кодом на місці старого текстового поля (statsLabel), бере його шрифт.
/// </summary>
public class EditorStatsView : MonoBehaviour
{
    TMP_Text spawns, wanderers, spikies, chasers, exit, path, history;
    Image pathBar;
    TMP_FontAsset font;
    Material fontMaterial;

    static readonly Color Good = new Color(0.30f, 0.78f, 0.45f);
    static readonly Color Bad = new Color(0.90f, 0.30f, 0.27f);
    static readonly Color Text = new Color(1f, 0.95f, 0.82f);

    /// <summary>Поставити наочну статистику замість текстового поля.</summary>
    public static EditorStatsView Replace(TMP_Text label, Sprite chipSprite, Sprite barSprite)
    {
        Transform parent = label.transform.parent;
        var go = new GameObject("StatsView", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
        label.gameObject.SetActive(false);

        // якщо поле лежало в рамці без layout-групи — розтягуємо на всю рамку
        var rt = (RectTransform)go.transform;
        var labelRt = (RectTransform)label.transform;
        rt.anchorMin = labelRt.anchorMin; rt.anchorMax = labelRt.anchorMax;
        rt.offsetMin = labelRt.offsetMin; rt.offsetMax = labelRt.offsetMax;
        if (label.TryGetComponent(out LayoutElement oldLe))
        {
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = Mathf.Max(oldLe.preferredHeight, 160f);
            le.flexibleWidth = 1f;
        }

        var view = go.AddComponent<EditorStatsView>();
        view.font = label.font;
        view.fontMaterial = label.fontSharedMaterial;
        view.Build(chipSprite, barSprite != null ? barSprite : chipSprite);
        return view;
    }

    void Build(Sprite chipSprite, Sprite barSprite)
    {
        var v = gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 6f; v.padding = new RectOffset(2, 2, 2, 2);
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;

        var grid = Rect("Counts", transform);
        var g = grid.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(80f, 52f); g.spacing = new Vector2(5f, 6f);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 3;
        g.childAlignment = TextAnchor.UpperCenter;
        grid.gameObject.AddComponent<LayoutElement>().preferredHeight = 110f;

        wanderers = Chip(grid, "enemy_slime", chipSprite);
        spikies = Chip(grid, "enemy_turtle", chipSprite);
        chasers = Chip(grid, "enemy_flower", chipSprite);
        spawns = Chip(grid, "player", chipSprite);
        exit = Chip(grid, "exit", chipSprite);

        var bar = Rect("Path", transform);
        pathBar = bar.gameObject.AddComponent<Image>();
        pathBar.sprite = barSprite; pathBar.type = Image.Type.Sliced;
        bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
        var row = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(12, 12, 0, 0);
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = false; row.childForceExpandHeight = true;
        path = Label(bar, 21f, TextAlignmentOptions.MidlineLeft);
        path.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        // історія змін — у тій самій смузі праворуч (видно, скільки кроків можна скасувати)
        history = Label(bar, 17f, TextAlignmentOptions.MidlineRight);
        history.color = new Color(1f, 1f, 1f, 0.85f);
    }

    TMP_Text Chip(RectTransform parent, string icon, Sprite chipSprite)
    {
        var chip = Rect(icon, parent);
        var bg = chip.gameObject.AddComponent<Image>();
        bg.sprite = chipSprite; bg.type = Image.Type.Sliced;
        var h = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(2, 8, 2, 2); h.spacing = 2f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        var img = Rect("Icon", chip).gameObject.AddComponent<Image>();
        img.sprite = Resources.Load<Sprite>("Icons/" + icon);
        img.raycastTarget = false;
        img.preserveAspect = true;
        var le = img.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = le.preferredHeight = 44f;

        TMP_Text t = Label(chip, 26f, TextAlignmentOptions.MidlineRight);
        t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        return t;
    }

    TMP_Text Label(RectTransform parent, float size, TextAlignmentOptions align)
    {
        var t = Rect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font; t.fontSharedMaterial = fontMaterial;
        t.fontSize = size; t.alignment = align; t.color = Text;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }


    /// <param name="canRandomExit">виходу немає, але є зламні блоки — вихід буде випадковим (RND)</param>
    public void Show(int spawnCount, int wanderCount, int spikyCount, int chaserCount, int exitCount, bool canRandomExit, bool passable, int undo, int redo)
    {
        spawns.text = spawnCount.ToString();
        spawns.color = spawnCount > 0 ? Text : Bad;
        wanderers.text = wanderCount.ToString();
        chasers.text = chaserCount.ToString();
        spikies.text = spikyCount.ToString();
        exit.text = exitCount == 1 ? "OK" : exitCount == 0 ? (canRandomExit ? "RND" : "—") : exitCount.ToString();
        exit.color = exitCount == 1 || (exitCount == 0 && canRandomExit) ? Text : Bad;
        path.text = passable ? "PATH OK" : "NO PATH";
        pathBar.color = passable ? Good : Bad;
        history.text = $"UNDO {undo} · REDO {redo}";
    }
}
