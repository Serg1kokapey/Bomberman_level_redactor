using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Музика сцен і вирівнювання гучності треків.
///
/// Bomberman → Setup Music: розкладає треки з Assets/Audio/Music по сценах у SoundLibrary
///   MainMenu    — Warriyo - Mortals
///   LevelEditor — Lobo Loco - Car Nights
///   Game        — REDCVT - Broken Leg, CSC Funk Band - Bad Banana Bread (по черзі)
/// і запускає вирівнювання.
///
/// Bomberman → Normalize Music: рахує «гучність» кожного треку (RMS по всьому треку без тиші)
/// і ставить кожному таку гучність, щоб усі звучали як найтихіший. Тоді в налаштуваннях
/// не доводиться крутити повзунок при переході між меню, редактором і грою.
/// </summary>
public static class MusicSetup
{
    const string Folder = "Assets/Audio/Music";
    const string LibraryPath = "Assets/Resources/Audio/SoundLibrary.asset";

    static readonly (string scene, string[] files)[] Plan =
    {
        ("MainMenu", new[] { "Warriyo - Mortals (feat. Laura Brehm).mp3" }),
        ("LevelEditor", new[] { "Lobo Loco - Car Nights.mp3" }),
        ("Game", new[] { "REDCVT - Broken Leg.mp3", "CSC Funk Band - Bad Banana Bread.mp3" }),
    };

    [MenuItem("Bomberman/Setup Music")]
    public static string Setup()
    {
        var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
        if (library == null) return "no SoundLibrary";

        var scenes = new List<SoundLibrary.SceneMusic>();
        foreach (var (scene, files) in Plan)
        {
            var tracks = new List<SoundLibrary.Track>();
            foreach (string file in files)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{file}");
                if (clip != null) tracks.Add(new SoundLibrary.Track { clip = clip, volume = 1f });
                else Debug.LogWarning($"MusicSetup: немає {Folder}/{file}");
            }
            scenes.Add(new SoundLibrary.SceneMusic { scene = scene, tracks = tracks.ToArray() });
        }
        library.sceneMusic = scenes.ToArray();
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        return Normalize();
    }

    [MenuItem("Bomberman/Normalize Music")]
    public static string Normalize()
    {
        var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
        if (library == null || library.sceneMusic == null) return "no music";

        var loudness = new Dictionary<SoundLibrary.Track, float>();
        foreach (var scene in library.sceneMusic)
            foreach (var track in scene.tracks)
                if (track.clip != null) loudness[track] = Loudness(track.clip);
        if (loudness.Count == 0) return "no tracks";

        float quietest = float.MaxValue;
        foreach (float l in loudness.Values) quietest = Mathf.Min(quietest, l);

        var log = new System.Text.StringBuilder();
        foreach (var pair in loudness)
        {
            pair.Key.volume = Mathf.Clamp01(quietest / pair.Value);
            log.Append($"{pair.Key.clip.name}: rms={pair.Value:F3} → volume {pair.Key.volume:F2}; ");
        }
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    /// <summary>
    /// Середньоквадратична гучність треку, без тихих місць (вступ, паузи) — щоб тиха інтро-частина
    /// не робила трек «тихішим», ніж він звучить насправді.
    /// </summary>
    static float Loudness(AudioClip clip)
    {
        string path = AssetDatabase.GetAssetPath(clip);
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        AudioClipLoadType original = settings.loadType;

        // дані семплів доступні лише для Decompress On Load
        if (original != AudioClipLoadType.DecompressOnLoad)
        {
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        clip.LoadAudioData();

        var data = new float[clip.samples * clip.channels];
        clip.GetData(data, 0);

        // блоки по ~50 мс; тихі блоки (нижче -40 дБ) не рахуємо
        int block = Mathf.Max(1, clip.frequency / 20) * clip.channels;
        double sum = 0; long count = 0;
        for (int start = 0; start + block <= data.Length; start += block)
        {
            double s = 0;
            for (int i = start; i < start + block; i++) s += data[i] * data[i];
            double rms = System.Math.Sqrt(s / block);
            if (rms < 0.01) continue;
            sum += s; count += block;
        }

        // назад у потоковий режим: довгий трек не тримаємо цілим у пам'яті
        settings.loadType = AudioClipLoadType.Streaming;
        importer.defaultSampleSettings = settings;
        importer.loadInBackground = true;
        importer.SaveAndReimport();

        return count > 0 ? (float)System.Math.Sqrt(sum / count) : 0.1f;
    }
}
