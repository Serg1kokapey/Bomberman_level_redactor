using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Вибір рівня: дві колонки — Original (вбудовані, Resources/Levels) і Creations (тека UserLevels),
/// прев'ю мапи вибраного рівня, кнопки Play і Back.
/// </summary>
public class LevelSelectPanel : MonoBehaviour
{
    [Header("Списки")]
    public Transform originalList;
    public Transform creationsList;
    public LevelListItem itemPrefab;
    [Tooltip("Напис, коли в UserLevels ще немає рівнів.")]
    public GameObject creationsEmptyLabel;

    [Header("Прев'ю")]
    public RawImage preview;
    public AspectRatioFitter previewFitter;
    public TMP_Text previewTitle;
    public TMP_Text previewInfo;

    [Header("Кнопки")]
    public Button playButton;
    public Button backButton;

    /// <summary>Панель закрили кнопкою Back.</summary>
    public event Action Closed;

    readonly List<(LevelListItem item, LevelFiles.Entry entry)> items = new List<(LevelListItem, LevelFiles.Entry)>();
    LevelFiles.Entry selected;
    string selectedJson;
    Texture2D previewTexture;

    void Awake()
    {
        if (playButton != null) playButton.onClick.AddListener(PlaySelected);
        if (backButton != null) backButton.onClick.AddListener(Close);
    }

    void OnEnable() => Populate();

    void OnDestroy()
    {
        if (previewTexture != null) Destroy(previewTexture);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    void Populate()
    {
        foreach (var (item, _) in items) Destroy(item.gameObject);
        items.Clear();

        foreach (LevelFiles.Entry e in LevelFiles.BuiltIn()) AddItem(originalList, e);

        List<LevelFiles.Entry> user = LevelFiles.UserLevels();
        foreach (LevelFiles.Entry e in user) AddItem(creationsList, e);
        if (creationsEmptyLabel != null) creationsEmptyLabel.SetActive(user.Count == 0);

        if (items.Count > 0) Select(items[0].entry);
        else ShowNothing();
    }

    void AddItem(Transform list, LevelFiles.Entry entry)
    {
        LevelListItem item = Instantiate(itemPrefab, list);
        item.Setup(entry.Name, () => Select(entry), PlaySelected);
        AudioManager.HookButton(item.GetComponent<Button>());
        items.Add((item, entry));
    }

    void Select(LevelFiles.Entry entry)
    {
        selected = entry;
        foreach (var (item, e) in items) item.SetSelected(e == entry);

        selectedJson = null;
        LevelData data = null;
        string error = null;
        try
        {
            selectedJson = entry.ReadJson();
            data = LevelPreview.Parse(selectedJson, out error);
        }
        catch (Exception ex)
        {
            error = "Не вдалося прочитати файл.";
            Debug.LogWarning($"LevelSelect: не вдалося прочитати {entry.Name}: {ex.Message}");
        }

        if (previewTexture != null) Destroy(previewTexture);
        previewTexture = null;

        if (data == null)
        {
            selectedJson = null;   // некоректний рівень у гру не передаємо
            ShowError(entry.Name, error);
            return;
        }

        previewTexture = LevelPreview.Render(data);
        preview.texture = previewTexture;
        preview.color = Color.white;
        if (previewFitter != null) previewFitter.aspectRatio = data.Width / (float)data.Height;

        previewTitle.text = string.IsNullOrEmpty(data.name) ? entry.Name : data.name;
        previewInfo.text = Describe(data, entry);
        playButton.interactable = true;
    }

    static string Describe(LevelData data, LevelFiles.Entry entry)
    {
        int wander = 0, spiky = 0, chaser = 0;
        for (int x = 0; x < data.Width; x++)
        for (int y = 0; y < data.Height; y++)
        {
            LevelData.LegendEntry e = data.Find(data.GetChar(x, y));
            if (e == null || e.type != LevelData.Types.Enemy) continue;
            switch (EnemyTypes.Normalize(e.enemy))
            {
                case EnemyTypes.Chaser: chaser++; break;
                case EnemyTypes.Spiky: spiky++; break;
                default: wander++; break;
            }
        }

        string time = data.timeLimit > 0 ? $"{data.timeLimit / 60}:{data.timeLimit % 60:00}" : "default";
        return $"{(entry.IsBuiltIn ? "Original" : "Creation")}  ·  {data.Width} × {data.Height}\n" +
               $"Monsters: {wander + spiky + chaser}  (slimes {wander}, turtles {spiky}, flowers {chaser})\n" +
               $"Time limit: {time}" + (data.noFlyingBomber ? "  ·  no flying bomber" : "");
    }

    void ShowError(string name, string reason)
    {
        preview.texture = null;
        preview.color = new Color(0f, 0f, 0f, 0.3f);
        previewTitle.text = name;
        previewInfo.text = "Цей рівень не можна зіграти.\n" + (reason ?? "Файл рівня пошкоджений.");
        playButton.interactable = false;
    }

    void ShowNothing()
    {
        selected = null;
        preview.texture = null;
        preview.color = new Color(0f, 0f, 0f, 0.3f);
        previewTitle.text = "No levels";
        previewInfo.text = "";
        playButton.interactable = false;
    }

    void PlaySelected()
    {
        if (selected == null || string.IsNullOrEmpty(selectedJson)) return;
        SceneFlow.PlayLevel(selected.Name, selectedJson);
    }
}
