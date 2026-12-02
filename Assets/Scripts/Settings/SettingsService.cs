using System;
using System.IO;
using UnityEngine;

/// <summary>Налаштування гравця. Зберігаються в settings.json (див. SettingsService).</summary>
[Serializable]
public class GameSettings
{
    [Range(0f, 1f)] public float masterVolume = 0.8f;
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    [Tooltip("Чутливість миші: швидкість прокрутки й перетягування камери в редакторі рівнів.")]
    [Range(0.2f, 3f)] public float sensitivity = 1f;

    [Tooltip("Сила трусіння камери від вибухів (0 — вимкнено).")]
    [Range(0f, 1f)] public float cameraShake = 1f;

    public bool fullscreen = true;

    [Tooltip("PS1-фільтр: великі пікселі, обмежена палітра, «тремтіння» вершин.")]
    public bool retroFilter = true;

    public void Clamp()
    {
        masterVolume = Mathf.Clamp01(masterVolume);
        musicVolume = Mathf.Clamp01(musicVolume);
        sfxVolume = Mathf.Clamp01(sfxVolume);
        sensitivity = Mathf.Clamp(sensitivity, 0.2f, 3f);
        cameraShake = Mathf.Clamp01(cameraShake);
    }
}

/// <summary>
/// Завантажує налаштування з локального конфіг-файлу при старті гри, застосовує їх
/// і зберігає зміни. Файл: Application.persistentDataPath/settings.json.
/// </summary>
public static class SettingsService
{
    const string FileName = "settings.json";

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public static GameSettings Current { get; private set; } = new GameSettings();

    /// <summary>Налаштування змінились (гучність, трусіння тощо) — слухачі підлаштовуються.</summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Changed = null; // підписники з попереднього запуску (без Domain Reload) уже знищені
        Load();
        ApplyScreenMode();
    }

    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var loaded = JsonUtility.FromJson<GameSettings>(File.ReadAllText(FilePath));
                if (loaded != null) Current = loaded;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SettingsService: не вдалося прочитати {FilePath} ({e.Message}) — стандартні налаштування.");
            Current = new GameSettings();
        }
        Current.Clamp();
    }

    public static void Save()
    {
        try
        {
            Current.Clamp();
            File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SettingsService: не вдалося зберегти {FilePath}: {e.Message}");
        }
    }

    /// <summary>Застосувати поточні налаштування (викликайте після зміни Current).</summary>
    public static void Apply()
    {
        Current.Clamp();
        ApplyScreenMode();
        Changed?.Invoke();
    }

    static void ApplyScreenMode()
    {
#if !UNITY_EDITOR
        bool wantFullscreen = Current.fullscreen;
        bool isFullscreen = Screen.fullScreenMode != FullScreenMode.Windowed;
        if (wantFullscreen == isFullscreen) return;

        if (wantFullscreen)
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        else
            Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
#endif
    }
}
