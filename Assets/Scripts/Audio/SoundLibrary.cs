using System;
using UnityEngine;

/// <summary>Звукові ефекти гри.</summary>
public enum Sfx
{
    Click,
    BombPlace,
    Explosion,
    PowerUp,
    EnemyDeath,
    PlayerDeath,
    Win,
    Lose
}

/// <summary>
/// Звуки й музика гри. Лежить у Resources/Audio/SoundLibrary, її читає AudioManager.
/// Кліпи генерує SoundGenerator (меню Bomberman → Generate Sounds), але їх можна замінити своїми.
/// </summary>
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Bomberman/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public Sfx id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Serializable]
    public class Track
    {
        public AudioClip clip;
        [Tooltip("Гучність треку. Підбирається автоматично (Bomberman → Normalize Music), щоб усі треки звучали однаково гучно.")]
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Serializable]
    public class SceneMusic
    {
        [Tooltip("Назва сцени (MainMenu, Game, LevelEditor).")]
        public string scene;
        [Tooltip("Один трек — грає по колу. Кілька — по черзі, починаючи з випадкового.")]
        public Track[] tracks;
    }

    [Tooltip("Музика для кожної сцени.")]
    public SceneMusic[] sceneMusic;

    [Tooltip("Запасна музика для сцен, яких немає в списку вище.")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.7f;

    public Entry[] effects;

    /// <summary>Плейлист сцени або null.</summary>
    public SceneMusic MusicFor(string scene)
    {
        if (sceneMusic == null) return null;
        foreach (var m in sceneMusic)
            if (m != null && m.scene == scene && m.tracks != null && m.tracks.Length > 0) return m;
        return null;
    }

    public Entry Get(Sfx id)
    {
        if (effects == null) return null;
        foreach (var e in effects)
            if (e.id == id) return e;
        return null;
    }
}
