using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Панель налаштувань (і в головному меню, і в паузі): гучність (загальна, музика, ефекти),
/// чутливість, трусіння камери, режим екрана. Зміни застосовуються одразу,
/// у файл зберігаються при закритті панелі.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [Header("Гучність")]
    public Slider masterVolume;
    public Slider musicVolume;
    public Slider sfxVolume;
    public TMP_Text masterValue;
    public TMP_Text musicValue;
    public TMP_Text sfxValue;

    [Header("Керування")]
    public Slider sensitivity;
    public TMP_Text sensitivityValue;
    public Slider cameraShake;
    public TMP_Text cameraShakeValue;

    [Header("Екран")]
    [Tooltip("0 — Fullscreen, 1 — Windowed.")]
    public TMP_Dropdown screenMode;

    [Tooltip("0 — On, 1 — Off.")]
    public TMP_Dropdown retroFilter;

    public Button backButton;

    /// <summary>Панель закрили (кнопкою Back або Esc).</summary>
    public event Action Closed;

    bool wired;

    void Awake() => Wire();

    void OnEnable()
    {
        Wire();
        Refresh();
    }

    void Wire()
    {
        if (wired) return;
        wired = true;
        foreach (Slider s in new[] { masterVolume, musicVolume, sfxVolume, sensitivity, cameraShake })
            if (s != null) s.onValueChanged.AddListener(_ => OnChanged());
        if (screenMode != null) screenMode.onValueChanged.AddListener(_ => OnChanged());
        if (retroFilter != null) retroFilter.onValueChanged.AddListener(_ => OnChanged());
        if (backButton != null) backButton.onClick.AddListener(Close);
    }

    /// <summary>Показати поточні значення з SettingsService.</summary>
    public void Refresh()
    {
        GameSettings s = SettingsService.Current;
        Set(masterVolume, s.masterVolume);
        Set(musicVolume, s.musicVolume);
        Set(sfxVolume, s.sfxVolume);
        Set(sensitivity, s.sensitivity);
        Set(cameraShake, s.cameraShake);
        if (screenMode != null) screenMode.SetValueWithoutNotify(s.fullscreen ? 0 : 1);
        if (retroFilter != null) retroFilter.SetValueWithoutNotify(s.retroFilter ? 0 : 1);
        UpdateLabels();
    }

    public void Close()
    {
        SettingsService.Save();
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    void OnChanged()
    {
        GameSettings s = SettingsService.Current;
        if (masterVolume != null) s.masterVolume = masterVolume.value;
        if (musicVolume != null) s.musicVolume = musicVolume.value;
        if (sfxVolume != null) s.sfxVolume = sfxVolume.value;
        if (sensitivity != null) s.sensitivity = sensitivity.value;
        if (cameraShake != null) s.cameraShake = cameraShake.value;
        if (screenMode != null) s.fullscreen = screenMode.value == 0;
        if (retroFilter != null) s.retroFilter = retroFilter.value == 0;
        SettingsService.Apply();
        UpdateLabels();
    }

    void UpdateLabels()
    {
        GameSettings s = SettingsService.Current;
        SetText(masterValue, Percent(s.masterVolume));
        SetText(musicValue, Percent(s.musicVolume));
        SetText(sfxValue, Percent(s.sfxVolume));
        SetText(sensitivityValue, s.sensitivity.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "x");
        SetText(cameraShakeValue, s.cameraShake <= 0f ? "OFF" : Percent(s.cameraShake));
    }

    static void Set(Slider slider, float value)
    {
        if (slider != null) slider.SetValueWithoutNotify(value);
    }

    static void SetText(TMP_Text label, string text)
    {
        if (label != null) label.text = text;
    }

    static string Percent(float v) => $"{Mathf.RoundToInt(v * 100f)}%";
}
