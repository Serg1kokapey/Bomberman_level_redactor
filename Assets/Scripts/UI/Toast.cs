using TMPro;
using UnityEngine;

/// <summary>
/// Коротке спливаюче повідомлення («Історія порожня», «Рівень успішно збережено»):
/// з'являється, тримається кілька секунд і плавно зникає. Працює і на паузі (unscaled time).
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class Toast : MonoBehaviour
{
    public TMP_Text label;
    [Min(0.1f)] public float duration = 2.2f;
    [Min(0.01f)] public float fade = 0.35f;

    CanvasGroup group;
    float shownAt = float.NegativeInfinity;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
    }

    public void Show(string text)
    {
        label.text = text;
        shownAt = Time.unscaledTime;
        transform.SetAsLastSibling();
    }

    void Update()
    {
        float t = Time.unscaledTime - shownAt;
        group.alpha = t < 0f || t > duration ? 0f
            : t < fade ? t / fade
            : t > duration - fade ? (duration - t) / fade
            : 1f;
    }
}
