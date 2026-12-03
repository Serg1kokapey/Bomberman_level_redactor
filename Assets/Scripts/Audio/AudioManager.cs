using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Музика і звукові ефекти. Створюється автоматично при старті гри й живе між сценами.
/// Музика своя для кожної сцени (SoundLibrary.sceneMusic): при переході між сценами з тим самим
/// плейлистом трек не перезапускається; у плейлисті з кількох треків вони грають по черзі.
/// Гучність = загальна × музика / ефекти (SettingsService); оновлюється одразу при зміні налаштувань.
/// Кнопки (UnityEngine.UI.Button) на кожній завантаженій сцені автоматично отримують звук кліку.
/// </summary>
public class AudioManager : MonoBehaviour
{
    const int SfxVoices = 10;

    public static AudioManager Instance { get; private set; }

    SoundLibrary library;
    AudioSource musicSource;
    SoundLibrary.SceneMusic playlist;
    int trackIndex;
    float trackVolume = 1f;
    Coroutine fade;
    bool musicStopped;   // музику вимкнули навмисно (StopMusic) — не вмикати наступний трек
    readonly List<AudioSource> voices = new List<AudioSource>();
    int nextVoice;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        go.AddComponent<AudioManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        library = Resources.Load<SoundLibrary>("Audio/SoundLibrary");
        if (library == null) Debug.LogWarning("AudioManager: немає Resources/Audio/SoundLibrary — гра буде без звуку.");

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;

        for (int i = 0; i < SfxVoices; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            voices.Add(source);
        }

        SettingsService.Changed += ApplyVolumes;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyVolumes();
        PlayMusicFor(SceneManager.GetActiveScene().name);
        HookButtons();
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SettingsService.Changed -= ApplyVolumes;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    /// <summary>Зіграти ефект. Безпечно викликати, навіть якщо AudioManager ще немає.</summary>
    public static void Play(Sfx id, float volumeScale = 1f, float pitchJitter = 0.04f)
    {
        if (Instance != null) Instance.PlayInternal(id, volumeScale, pitchJitter);
    }

    /// <summary>Додати звук кліку кнопці, створеній під час гри.</summary>
    public static void HookButton(Button button)
    {
        if (button == null || button.GetComponent<ClickSoundMarker>() != null) return;
        button.gameObject.AddComponent<ClickSoundMarker>();
        button.onClick.AddListener(() => Play(Sfx.Click, 1f, 0f));
    }

    void PlayInternal(Sfx id, float volumeScale, float pitchJitter)
    {
        SoundLibrary.Entry entry = library != null ? library.Get(id) : null;
        if (entry == null || entry.clip == null) return;

        AudioSource source = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Count;

        GameSettings s = SettingsService.Current;
        source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        source.volume = s.masterVolume * s.sfxVolume * entry.volume * volumeScale;
        source.clip = entry.clip;
        source.Play();
    }

    /// <summary>Різко (за fadeTime секунд) вимкнути музику — напр., коли гине гравець.</summary>
    public static void StopMusic(float fadeTime = 0.1f)
    {
        if (Instance == null) return;
        Instance.musicStopped = true;
        if (!Instance.musicSource.isPlaying) return;
        if (Instance.fade != null) Instance.StopCoroutine(Instance.fade);
        Instance.fade = Instance.StartCoroutine(Instance.FadeOut(fadeTime));
    }

    System.Collections.IEnumerator FadeOut(float time)
    {
        float start = musicSource.volume;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            musicSource.volume = Mathf.Lerp(start, 0f, t / time);
            yield return null;
        }
        musicSource.Stop();
        ApplyVolumes();
        fade = null;
    }

    void PlayMusicFor(string sceneName)
    {
        if (library == null) return;
        SoundLibrary.SceneMusic next = library.MusicFor(sceneName);

        // той самий плейлист і музика грає — не перезапускаємо (напр., рестарт рівня без смерті)
        if (next != null && next == playlist && musicSource.isPlaying) return;
        if (fade != null) { StopCoroutine(fade); fade = null; }
        musicStopped = false;

        playlist = next;
        if (playlist == null)
        {
            if (library.music == null) { musicSource.Stop(); return; }
            trackVolume = 1f;
            Play(library.music, loop: true);
            return;
        }
        trackIndex = Random.Range(0, playlist.tracks.Length);
        PlayTrack();
    }

    void PlayTrack()
    {
        SoundLibrary.Track track = playlist.tracks[trackIndex];
        trackVolume = track.volume;
        Play(track.clip, loop: playlist.tracks.Length == 1);
    }

    void Play(AudioClip clip, bool loop)
    {
        musicSource.clip = clip;
        musicSource.loop = loop;
        ApplyVolumes();
        if (clip != null) musicSource.Play();
    }

    void Update()
    {
        // плейлист з кількох треків: коли трек скінчився — наступний (але не після StopMusic)
        if (playlist == null || playlist.tracks.Length < 2 || musicStopped || musicSource.isPlaying) return;
        trackIndex = (trackIndex + 1) % playlist.tracks.Length;
        PlayTrack();
    }

    void ApplyVolumes()
    {
        GameSettings s = SettingsService.Current;
        float baseVolume = library != null ? library.musicVolume : 1f;
        musicSource.volume = s.masterVolume * s.musicVolume * baseVolume * trackVolume;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HookButtons();
        PlayMusicFor(scene.name);
    }

    static void HookButtons()
    {
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include))
            HookButton(b);
    }

    /// <summary>Позначка «кнопці вже додано звук», щоб не додавати двічі.</summary>
    class ClickSoundMarker : MonoBehaviour { }
}
