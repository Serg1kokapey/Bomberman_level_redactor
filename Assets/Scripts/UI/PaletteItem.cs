using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Кнопка в палітрі редактора: мініатюра + назва + рамка вибору.</summary>
[RequireComponent(typeof(Button))]
public class PaletteItem : MonoBehaviour
{
    public RawImage icon;
    public TMP_Text label;
    [Tooltip("Рамка, видима, коли цей пункт вибраний.")]
    public GameObject selectedFrame;

    public void Setup(Texture texture, string text, Action onClick)
    {
        icon.texture = texture;
        label.text = text;
        Button button = GetComponent<Button>();
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick?.Invoke());
        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (selectedFrame != null) selectedFrame.SetActive(selected);
    }
}
