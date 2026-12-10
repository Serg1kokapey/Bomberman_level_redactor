using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Діалог «Відкрити рівень» у редакторі: список файлів з теки UserLevels, прев'ю, Open / Cancel.
/// Подвійний клік по рядку теж відкриває.
/// </summary>
public class LoadLevelDialog : MonoBehaviour
{
    public Transform list;
    public LevelListItem itemPrefab;
    public GameObject emptyLabel;
    public RawImage preview;
    public AspectRatioFitter previewFitter;
    public TMP_Text info;
    public Button openButton;
    public Button cancelButton;

    public bool IsOpen => gameObject.activeSelf;

    readonly List<(LevelListItem item, LevelFiles.Entry entry)> items = new List<(LevelListItem, LevelFiles.Entry)>();
    LevelFiles.Entry selected;
    Action<LevelFiles.Entry> onOpen;
    Texture2D previewTexture;

    void Awake()
    {
        openButton.onClick.AddListener(OpenSelected);
        cancelButton.onClick.AddListener(Close);
    }

    void OnDestroy()
    {
        if (previewTexture != null) Destroy(previewTexture);
    }

    public void Show(Action<LevelFiles.Entry> open)
    {
        onOpen = open;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        foreach (var (item, _) in items) Destroy(item.gameObject);
        items.Clear();
        selected = null;

        List<LevelFiles.Entry> entries = LevelFiles.UserLevels();
        foreach (LevelFiles.Entry e in entries)
        {
            LevelListItem item = Instantiate(itemPrefab, list);
            item.Setup(e.Name, () => Select(e), OpenSelected);
            AudioManager.HookButton(item.GetComponent<Button>());
            items.Add((item, e));
        }
        emptyLabel.SetActive(entries.Count == 0);

        if (entries.Count > 0) Select(entries[0]);
        else ShowPreview(null, "");
    }

    public void Close() => gameObject.SetActive(false);

    void Select(LevelFiles.Entry entry)
    {
        selected = entry;
        foreach (var (item, e) in items) item.SetSelected(e == entry);

        LevelData data = null;
        string error = null;
        try { data = LevelPreview.Parse(entry.ReadJson(), out error); }
        catch (Exception ex) { error = "Не вдалося прочитати файл."; Debug.LogWarning($"LoadLevelDialog: {entry.Name}: {ex.Message}"); }

        if (data == null) ShowPreview(null, "Не можна відкрити: " + (error ?? "файл пошкоджений."));
        else ShowPreview(data, $"{data.Width} × {data.Height}");
    }

    void ShowPreview(LevelData data, string text)
    {
        if (previewTexture != null) Destroy(previewTexture);
        previewTexture = data != null ? LevelPreview.Render(data) : null;
        preview.texture = previewTexture;
        preview.color = previewTexture != null ? Color.white : new Color(0f, 0f, 0f, 0.3f);
        if (previewFitter != null && data != null) previewFitter.aspectRatio = data.Width / (float)data.Height;
        info.text = text;
        openButton.interactable = data != null;
    }

    void OpenSelected()
    {
        if (selected == null || !openButton.interactable) return;
        Close();
        onOpen?.Invoke(selected);
    }
}
