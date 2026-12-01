using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Рядок у списку рівнів (меню вибору рівня, діалог завантаження в редакторі).
/// Клік — вибрати, подвійний клік — відкрити/грати.
/// </summary>
[RequireComponent(typeof(Button))]
public class LevelListItem : MonoBehaviour, IPointerClickHandler
{
    public TMP_Text label;
    public Image background;
    public Color normalColor = new Color(0.16f, 0.19f, 0.27f);
    public Color selectedColor = new Color(0.18f, 0.44f, 0.86f);

    Action onSelect;
    Action onActivate;

    public void Setup(string text, Action select, Action activate)
    {
        if (label != null) label.text = text;
        onSelect = select;
        onActivate = activate;
        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (background != null) background.color = selected ? selectedColor : normalColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        onSelect?.Invoke();
        if (eventData.clickCount >= 2) onActivate?.Invoke();
    }
}
