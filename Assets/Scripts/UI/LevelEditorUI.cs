using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Choice = ModalDialog.Choice;

/// <summary>
/// Інтерфейс редактора рівнів: палітра (будується з BlockLibrary — нова текстура в теці одразу стає
/// пунктом палітри), верхня панель дій, параметри рівня, рядок стану, діалоги і сповіщення.
/// Уся логіка змін рівня — у LevelEditorController; тут лише кнопки, поля й вікна.
/// </summary>
public class LevelEditorUI : MonoBehaviour
{
    [Header("Палітра")]
    public Transform paletteContent;
    public TMP_Text sectionHeaderPrefab;
    public RectTransform sectionGridPrefab;
    public PaletteItem paletteItemPrefab;

    [Header("Верхня панель")]
    public TMP_Text titleLabel;
    public Button newButton;
    public Button loadButton;
    public Button saveButton;
    public Button undoButton;
    public Button redoButton;
    public Button testPlayButton;
    public Button menuButton;

    [Header("Параметри рівня")]
    public TMP_InputField widthInput;
    public TMP_InputField heightInput;
    public Button applySizeButton;
    public TMP_InputField timeInput;
    public TMP_Dropdown floorADropdown;
    public TMP_Dropdown floorBDropdown;
    [Tooltip("Кнопка-перемикач літаючого бомбардувальника.")]
    public Button flyerToggle;
    public TMP_Text flyerLabel;
    public Sprite toggleOnSprite;
    public Sprite toggleOffSprite;
    public TMP_Text statsLabel;
    [Tooltip("Фон «плашок» наочної статистики (EditorStatsView). Порожньо — лишається текстова статистика.")]
    public Sprite statsChipSprite;
    [Tooltip("Фон смуги «PATH OK / NO PATH» (фарбується в зелений/червоний).")]
    public Sprite statsBarSprite;
    public Button refreshBlocksButton;
    public Button openBlocksFolderButton;

    [Header("Рядок стану")]
    public TMP_Text statusLabel;

    [Header("Вікна")]
    public ModalDialog dialog;
    public LoadLevelDialog loadDialog;
    public Toast toast;

    static readonly Color SpawnColor = new Color(0.27f, 0.55f, 1f);
    static readonly Color WanderColor = new Color(0.92f, 0.24f, 0.43f);
    static readonly Color ChaserColor = new Color(1f, 0.59f, 0.12f);
    static readonly Color SpikyColor = new Color(0.25f, 0.45f, 1f);

    const string Hint = "LMB paint  ·  RMB erase  ·  Wheel zoom  ·  MMB / WASD pan  ·  Ctrl+Z / Ctrl+Y undo / redo  ·  Ctrl+S save  ·  F5 test";

    const string ExitHint = "Exit: click an empty cell for an open exit, or a breakable block to hide the exit under it  ·  a block placed on the exit hides it  ·  no exit at all = random exit under one of the blocks";

    const string SpawnHint = "Player spawn: you can place several — each game the player starts at a random one";

    LevelEditorController editor;
    EditorStatsView statsView;
    CommandHistory subscribedHistory;
    readonly List<(PaletteItem item, EditorCell brush)> palette = new List<(PaletteItem, EditorCell)>();
    readonly List<GameObject> paletteObjects = new List<GameObject>();
    readonly List<string> floorIds = new List<string>();

    /// <summary>Відкрито вікно — редактор не малює і не реагує на клавіші.</summary>
    public bool IsBlockingInput => (dialog != null && dialog.IsOpen) || (loadDialog != null && loadDialog.IsOpen);

    public void Init(LevelEditorController controller)
    {
        editor = controller;
        editor.LevelReplaced += OnLevelReplaced;

        newButton.onClick.AddListener(BeginNew);
        loadButton.onClick.AddListener(BeginLoad);
        saveButton.onClick.AddListener(BeginSave);
        undoButton.onClick.AddListener(editor.Undo);
        redoButton.onClick.AddListener(editor.Redo);
        testPlayButton.onClick.AddListener(BeginTestPlay);
        menuButton.onClick.AddListener(BeginBackToMenu);

        applySizeButton.onClick.AddListener(ApplySize);
        widthInput.onSubmit.AddListener(_ => ApplySize());
        heightInput.onSubmit.AddListener(_ => ApplySize());
        timeInput.onEndEdit.AddListener(OnTimeEdited);
        floorADropdown.onValueChanged.AddListener(_ => OnFloorChanged());
        floorBDropdown.onValueChanged.AddListener(_ => OnFloorChanged());
        if (flyerToggle != null) flyerToggle.onClick.AddListener(() => editor.SetFlyingBomber(!editor.Level.FlyingBomber));
        refreshBlocksButton.onClick.AddListener(RefreshBlocks);
        openBlocksFolderButton.onClick.AddListener(OpenBlocksFolder);

        dialog.gameObject.SetActive(false);
        loadDialog.gameObject.SetActive(false);

        if (statsChipSprite != null && statsLabel != null) statsView = EditorStatsView.Replace(statsLabel, statsChipSprite, statsBarSprite);

        BuildPalette();
        OnLevelReplaced();
    }

    void OnDestroy()
    {
        if (editor != null) editor.LevelReplaced -= OnLevelReplaced;
        if (subscribedHistory != null) subscribedHistory.Changed -= RefreshFields;
    }

    void Update()
    {
        if (editor == null) return;
        Vector2Int? cell = editor.HoverCell;
        string hint = EditorSession.Brush.kind == EditorCellKind.Exit ? ExitHint
                    : EditorSession.Brush.kind == EditorCellKind.Spawn ? SpawnHint : Hint;
        statusLabel.text = cell.HasValue ? $"Cell ({cell.Value.x}, {cell.Value.y})      {hint}" : hint;
    }

    public void ShowToast(string message) => toast.Show(message);

    // ==================================================================
    // Палітра
    // ==================================================================

    void BuildPalette()
    {
        foreach (GameObject go in paletteObjects) Destroy(go);
        paletteObjects.Clear();
        palette.Clear();

        RectTransform tools = Section("TOOLS");
        AddItem(tools, IconFactory.Cross(), "Eraser", EditorCell.Empty);

        RectTransform walls = Section("WALLS");
        foreach (BlockLibrary.Block b in BlockLibrary.Get(BlockCategory.Wall))
            AddItem(walls, b.Texture, Label(b), EditorCell.Wall(b.Id));

        RectTransform breakables = Section("BREAKABLE BLOCKS");
        foreach (BlockLibrary.Block b in BlockLibrary.Get(BlockCategory.Breakable))
            AddItem(breakables, b.Texture, Label(b), EditorCell.Breakable(b.Id));

        RectTransform objects = Section("OBJECTS");
        AddItem(objects, Icon("player", () => IconFactory.Disc(SpawnColor)), "Player spawn", EditorCell.Spawn());
        AddItem(objects, Icon("enemy_slime", () => IconFactory.Disc(WanderColor)), EnemyTypes.DisplayName(EnemyTypes.Wander), EditorCell.Enemy(EnemyTypes.Wander));
        AddItem(objects, Icon("enemy_turtle", () => IconFactory.Disc(SpikyColor)), EnemyTypes.DisplayName(EnemyTypes.Spiky), EditorCell.Enemy(EnemyTypes.Spiky));
        AddItem(objects, Icon("enemy_flower", () => IconFactory.Disc(ChaserColor)), EnemyTypes.DisplayName(EnemyTypes.Chaser), EditorCell.Enemy(EnemyTypes.Chaser));
        AddItem(objects, Icon("exit", IconFactory.ExitDoor), "Exit", EditorCell.Exit(null));

        // вибраний пензель міг зникнути (видалили текстуру) — тоді беремо першу стіну
        if (!palette.Exists(p => p.brush.Equals(EditorSession.Brush)))
            EditorSession.Brush = palette.Count > 1 ? palette[1].brush : EditorCell.Empty;
        HighlightBrush();
    }

    /// <summary>Знімок моделі з Resources/Icons (Bomberman → Render Icons); якщо його немає — запасна намальована іконка.</summary>
    static Texture Icon(string name, Func<Texture2D> fallback)
    {
        var tex = Resources.Load<Texture2D>("Icons/" + name);
        return tex != null ? tex : fallback();
    }

    static string Label(BlockLibrary.Block b) => b.IsUserBlock ? b.DisplayName + " (user)" : b.DisplayName;

    RectTransform Section(string title)
    {
        TMP_Text header = Instantiate(sectionHeaderPrefab, paletteContent);
        header.text = title;
        header.gameObject.SetActive(true);
        RectTransform grid = Instantiate(sectionGridPrefab, paletteContent);
        grid.gameObject.SetActive(true);
        paletteObjects.Add(header.gameObject);
        paletteObjects.Add(grid.gameObject);
        return grid;
    }

    void AddItem(RectTransform parent, Texture icon, string label, EditorCell brush)
    {
        PaletteItem item = Instantiate(paletteItemPrefab, parent);
        item.gameObject.SetActive(true);
        item.Setup(icon, label, () => SelectBrush(brush));
        AudioManager.HookButton(item.GetComponent<Button>());
        palette.Add((item, brush));
    }

    void SelectBrush(EditorCell brush)
    {
        EditorSession.Brush = brush;
        HighlightBrush();
    }

    void HighlightBrush()
    {
        foreach (var (item, brush) in palette) item.SetSelected(brush.Equals(EditorSession.Brush));
    }

    // ==================================================================
    // Параметри рівня
    // ==================================================================

    void OnLevelReplaced()
    {
        if (subscribedHistory != null) subscribedHistory.Changed -= RefreshFields;
        subscribedHistory = editor.History;
        subscribedHistory.Changed += RefreshFields;
        RefreshFloorOptions();
        RefreshFields();
    }

    void RefreshFields()
    {
        EditorLevel level = editor.Level;
        widthInput.SetTextWithoutNotify(level.Width.ToString());
        heightInput.SetTextWithoutNotify(level.Height.ToString());
        timeInput.SetTextWithoutNotify(level.TimeLimit.ToString());
        if (flyerLabel != null) flyerLabel.text = level.FlyingBomber ? "FLYING BOMBER: ON" : "FLYING BOMBER: OFF";
        if (flyerToggle != null && toggleOnSprite != null && toggleOffSprite != null)
            flyerToggle.image.sprite = level.FlyingBomber ? toggleOnSprite : toggleOffSprite;
        floorADropdown.SetValueWithoutNotify(Mathf.Max(0, floorIds.IndexOf(level.FloorA)));
        floorBDropdown.SetValueWithoutNotify(string.IsNullOrEmpty(level.FloorB) ? 0 : floorIds.IndexOf(level.FloorB) + 1);

        string file = EditorSession.FileName ?? "unsaved";
        titleLabel.text = $"LEVEL EDITOR   <color=#8A93A8>{file}{(EditorSession.IsDirty ? " *" : "")}</color>";

        int spawns = level.FindAll(EditorCellKind.Spawn).Count;
        int exits = level.FindAll(EditorCellKind.Exit).Count;
        int chasers = 0, spikies = 0, wanderers = 0;
        foreach (Vector2Int c in level.FindAll(EditorCellKind.Enemy))
            switch (level.Get(c).enemy)
            {
                case EnemyTypes.Chaser: chasers++; break;
                case EnemyTypes.Spiky: spikies++; break;
                default: wanderers++; break;
            }
        LevelValidator.Result validation = LevelValidator.Validate(level);

        if (statsView != null)
        {
            statsView.Show(spawns, wanderers, spikies, chasers, exits, level.FindAll(EditorCellKind.Breakable).Count > 0, validation.IsValid, editor.History.UndoCount, editor.History.RedoCount);
            return;
        }

        statsLabel.text =
            $"Player spawns: {spawns}\n" +
            $"Enemies: {wanderers + spikies + chasers}\n" +
            $"Exit: {(exits == 1 ? "yes" : exits == 0 ? "random" : exits.ToString())}\n" +
            $"Passable: {(validation.IsValid ? "<color=#7BEBA0>yes</color>" : "<color=#FF7A6B>no</color>")}\n" +
            $"History: {editor.History.UndoCount} undo / {editor.History.RedoCount} redo";
    }

    void RefreshFloorOptions()
    {
        floorIds.Clear();
        var options = new List<TMP_Dropdown.OptionData>();
        foreach (BlockLibrary.Block b in BlockLibrary.Get(BlockCategory.Floor))
        {
            floorIds.Add(b.Id);
            options.Add(new TMP_Dropdown.OptionData(Label(b)));
        }
        floorADropdown.ClearOptions();
        floorADropdown.AddOptions(options);

        floorBDropdown.ClearOptions();
        floorBDropdown.AddOptions(new List<TMP_Dropdown.OptionData> { new TMP_Dropdown.OptionData("Same as A") });
        floorBDropdown.AddOptions(options);
    }

    void OnFloorChanged()
    {
        if (floorIds.Count == 0) return;
        string a = floorIds[Mathf.Clamp(floorADropdown.value, 0, floorIds.Count - 1)];
        string b = floorBDropdown.value == 0 ? null : floorIds[Mathf.Clamp(floorBDropdown.value - 1, 0, floorIds.Count - 1)];
        editor.SetFloor(a, b);
    }

    void ApplySize()
    {
        if (!int.TryParse(widthInput.text, out int w) || !int.TryParse(heightInput.text, out int h))
        {
            RefreshFields();
            return;
        }
        if (w < EditorLevel.MinSize || h < EditorLevel.MinSize || w > EditorLevel.MaxSize || h > EditorLevel.MaxSize)
            ShowToast($"Розмір поля — від {EditorLevel.MinSize} до {EditorLevel.MaxSize} клітинок");
        editor.ApplySize(w, h);
        RefreshFields();
    }

    void OnTimeEdited(string text)
    {
        if (int.TryParse(text, out int seconds)) editor.SetTimeLimit(seconds);
        RefreshFields();
    }

    // ==================================================================
    // Дії з діалогами
    // ==================================================================

    /// <summary>Підтвердження, якщо є незбережені зміни.</summary>
    void ConfirmDiscard(Action proceed)
    {
        if (!EditorSession.IsDirty)
        {
            proceed();
            return;
        }
        dialog.Show("UNSAVED CHANGES", "Незбережені зміни буде втрачено. Продовжити?",
            new Choice("CONTINUE", proceed),
            new Choice("CANCEL", (Action)null));
    }

    void BeginNew() => ConfirmDiscard(editor.NewLevel);

    void BeginLoad() => ConfirmDiscard(() => loadDialog.Show(entry =>
    {
        if (!editor.OpenLevel(entry, out string error))
            dialog.Show("CANNOT OPEN", $"Файл «{entry.Name}» не вдалося відкрити:\n\n{error}", new Choice("OK", (Action)null));
    }));

    void BeginBackToMenu() => ConfirmDiscard(editor.BackToMenu);

    public void BeginTestPlay()
    {
        if (!editor.TestPlay())
            dialog.Show("CANNOT START TEST", "Неможливо запустити тест: на рівні немає точки спавну гравця.", new Choice("OK", (Action)null));
    }

    /// <summary>Зберегти: спершу валідація (BFS), потім назва файлу, потім захист від перезапису.</summary>
    public void BeginSave()
    {
        LevelValidator.Result result = LevelValidator.Validate(editor.Level);
        if (!result.IsValid)
        {
            dialog.Show("CANNOT SAVE", "Рівень неможливо пройти, тому його не збережено:\n\n" + result.Message,
                new Choice("OK", (Action)null));
            return;
        }

        string suggested = EditorSession.FileName ?? LevelFiles.SanitizeName(editor.Level.Name);
        dialog.ShowInput("SAVE LEVEL", "Назва файлу (у теці UserLevels):", suggested,
            new Choice("SAVE", name => SaveNamed(name)),
            new Choice("CANCEL", (Action)null));
    }

    void SaveNamed(string rawName)
    {
        string name = LevelFiles.SanitizeName(rawName);
        bool isSameFile = string.Equals(name, EditorSession.FileName, StringComparison.OrdinalIgnoreCase);
        if (LevelFiles.Exists(name) && !isSameFile)
        {
            string unique = LevelFiles.MakeUnique(name);
            dialog.Show("FILE EXISTS", $"Рівень «{name}» уже існує. Перезаписати його чи зберегти як «{unique}»?",
                new Choice("OVERWRITE", () => DoSave(name)),
                new Choice("ADD SUFFIX", () => DoSave(unique)),
                new Choice("CANCEL", (Action)null));
            return;
        }
        DoSave(name);
    }

    void DoSave(string name)
    {
        try
        {
            editor.SaveAs(name);
            RefreshFields();
            ShowToast("Рівень успішно збережено");
        }
        catch (Exception e)
        {
            dialog.Show("SAVE FAILED", "Не вдалося записати файл:\n" + e.Message, new Choice("OK", (Action)null));
        }
    }

    // ==================================================================
    // Блоки з тек
    // ==================================================================

    void RefreshBlocks()
    {
        BlockLibrary.Reload();
        LevelPreview.ClearCache();
        BuildPalette();
        RefreshFloorOptions();
        RefreshFields();
        editor.view.RebuildAll();
        ShowToast($"Блоки оновлено: стін {BlockLibrary.Get(BlockCategory.Wall).Count}, " +
                  $"зламних {BlockLibrary.Get(BlockCategory.Breakable).Count}, " +
                  $"підлоги {BlockLibrary.Get(BlockCategory.Floor).Count}");
    }

    void OpenBlocksFolder()
    {
        UserDataPaths.BlocksFolder(BlockCategory.Wall); // гарантуємо, що підтеки існують
        UserDataPaths.BlocksFolder(BlockCategory.Breakable);
        UserDataPaths.BlocksFolder(BlockCategory.Floor);
        Application.OpenURL("file:///" + UserDataPaths.UserBlocks.Replace('\\', '/'));
    }
}
