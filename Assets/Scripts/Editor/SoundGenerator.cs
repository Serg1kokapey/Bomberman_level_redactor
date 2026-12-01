using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Синтезує звукові ефекти й фонову музику (чіптюн-петля) і зберігає їх як WAV
/// в Assets/Resources/Audio, а також створює/оновлює SoundLibrary.
/// Запуск: меню Bomberman → Generate Sounds. Усе згенеровано кодом, сторонніх семплів немає.
/// </summary>
public static class SoundGenerator
{
    const int Rate = 22050;
    const string Folder = "Assets/Resources/Audio";
    const string LibraryPath = Folder + "/SoundLibrary.asset";

    static System.Random rnd;

    [MenuItem("Bomberman/Generate Sounds")]
    public static void GenerateAll()
    {
        Directory.CreateDirectory(Folder);
        rnd = new System.Random(1234);

        Write("sfx_click", Click());
        Write("sfx_bomb_place", BombPlace());
        Write("sfx_explosion", Explosion());
        Write("sfx_powerup", PowerUp());
        Write("sfx_enemy_death", EnemyDeath());
        Write("sfx_player_death", PlayerDeath());
        Write("sfx_win", Win());
        Write("sfx_lose", Lose());
        Write("music_loop", Music());

        AssetDatabase.Refresh();
        foreach (string path in Directory.GetFiles(Folder, "*.wav"))
            ConfigureImporter(path.Replace('\\', '/'));

        BuildLibrary();
        Debug.Log("SoundGenerator: звуки згенеровано в " + Folder);
    }

    // ==================================================================
    // Ефекти
    // ==================================================================

    static float[] Click()
    {
        var b = Buffer(0.06f);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            b[i] = Mathf.Sin(2f * Mathf.PI * 1250f * t) * Mathf.Exp(-t * 70f) * 0.6f;
        }
        return b;
    }

    static float[] BombPlace()
    {
        var b = Buffer(0.2f);
        float phase = 0f;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(260f, 110f, t / 0.2f);
            phase += 2f * Mathf.PI * f / Rate;
            float thunk = Mathf.Sin(phase) * Mathf.Exp(-t * 20f);
            float click = t < 0.008f ? Noise() * (1f - t / 0.008f) * 0.4f : 0f;
            b[i] = (thunk * 0.8f + click);
        }
        return b;
    }

    static float[] Explosion()
    {
        const float dur = 1.1f;
        var b = Buffer(dur);
        float lp = 0f, lp2 = 0f, phase = 0f;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float k = Mathf.Lerp(0.45f, 0.03f, Mathf.Pow(t / dur, 0.5f)); // «зріз» шуму падає — звук глухне
            lp += (Noise() - lp) * k;
            lp2 += (lp - lp2) * k;
            float attack = Mathf.Clamp01(t / 0.004f);
            float noiseEnv = Mathf.Exp(-t * 4f) * attack;

            float f = Mathf.Lerp(90f, 32f, Mathf.Clamp01(t / 0.5f));
            phase += 2f * Mathf.PI * f / Rate;
            float thump = Mathf.Sin(phase) * Mathf.Exp(-t * 6f) * attack;

            b[i] = SoftClip((lp2 * 1.6f * noiseEnv + thump * 0.9f) * 1.3f);
        }
        return b;
    }

    static float[] PowerUp()
    {
        int[] notes = { 72, 76, 79, 84 };
        var b = Buffer(0.5f);
        float step = 0.075f;
        for (int n = 0; n < notes.Length; n++)
        {
            float len = n == notes.Length - 1 ? 0.22f : step;
            AddTone(b, n * step, len, Freq(notes[n]), Wave.Square50, 0.32f, 9f);
        }
        return b;
    }

    static float[] EnemyDeath()
    {
        const float dur = 0.45f;
        var b = Buffer(dur);
        float phase = 0f;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = 700f * Mathf.Pow(120f / 700f, t / dur) * (1f + Mathf.Sin(t * 45f) * 0.06f);
            phase += f / Rate;
            float env = 1f - t / dur;
            b[i] = Square(phase, 0.25f) * env * 0.35f;
        }
        return b;
    }

    static float[] PlayerDeath()
    {
        int[] notes = { 76, 72, 69, 64 };
        var b = Buffer(1.2f);
        for (int n = 0; n < notes.Length; n++)
        {
            float len = n == notes.Length - 1 ? 0.6f : 0.2f;
            AddTone(b, n * 0.2f, len, Freq(notes[n]), Wave.Triangle, 0.5f, n == notes.Length - 1 ? 3f : 6f, bend: -0.06f);
            AddTone(b, n * 0.2f, len, Freq(notes[n] - 12), Wave.Square25, 0.12f, 6f);
        }
        return b;
    }

    static float[] Win()
    {
        int[] arp = { 72, 76, 79, 84 };
        var b = Buffer(1.8f);
        for (int n = 0; n < arp.Length; n++)
            AddTone(b, n * 0.1f, 0.12f, Freq(arp[n]), Wave.Square50, 0.25f, 8f);
        foreach (int note in new[] { 72, 76, 79, 84 })
            AddTone(b, 0.42f, 1.3f, Freq(note), Wave.Triangle, 0.22f, 2.2f);
        AddTone(b, 0.42f, 1.3f, Freq(48), Wave.Square25, 0.12f, 2.2f);
        return b;
    }

    static float[] Lose()
    {
        int[] notes = { 67, 63, 60, 55 };
        var b = Buffer(1.6f);
        for (int n = 0; n < notes.Length; n++)
        {
            float len = n == notes.Length - 1 ? 0.8f : 0.24f;
            AddTone(b, n * 0.25f, len, Freq(notes[n]), Wave.Triangle, 0.45f, n == notes.Length - 1 ? 2.5f : 5f);
            AddTone(b, n * 0.25f, len, Freq(notes[n] - 12), Wave.Square50, 0.1f, 5f);
        }
        return b;
    }

    // ==================================================================
    // Музика: 8 тактів у ля мінорі, 128 BPM, безшовна петля
    // ==================================================================

    static float[] Music()
    {
        const float bpm = 128f;
        float beat = 60f / bpm;
        const int bars = 8;
        var b = Buffer(bars * 4 * beat);

        // акорди по тактах: Am F C G Am F G E (корінь, терція, квінта)
        int[][] chords =
        {
            new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 },
            new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 }, new[] { 52, 56, 59 }
        };

        // мелодія: по нотi на долю (-1 — пауза)
        int[] melody =
        {
            69, 72, 76, 74,   72, 69, 65, 69,   67, 72, 76, 79,   74, 71, 67, 71,
            76, 74, 72, 69,   72, 74, 76, 77,   79, 77, 74, 71,   68, 71, 76, -1
        };

        int[] arpPattern = { 0, 1, 2, 1, 0, 2, 3, 2 };

        for (int bar = 0; bar < bars; bar++)
        {
            int[] chord = chords[bar];
            float barStart = bar * 4 * beat;

            // бас: вісімки, корінь / октава
            for (int e = 0; e < 8; e++)
            {
                int note = chord[0] - 24 + (e % 2 == 1 ? 12 : 0);
                AddTone(b, barStart + e * beat / 2f, beat / 2f * 0.9f, Freq(note), Wave.Triangle, 0.32f, 3f, loop: true);
            }

            // арпеджіо: шістнадцяті з тонів акорду
            for (int s = 0; s < 16; s++)
            {
                int idx = arpPattern[s % arpPattern.Length];
                int note = idx == 3 ? chord[0] + 12 : chord[idx];
                AddTone(b, barStart + s * beat / 4f, beat / 4f * 0.8f, Freq(note + 12), Wave.Square25, 0.06f, 14f, loop: true);
            }

            // мелодія
            for (int q = 0; q < 4; q++)
            {
                int note = melody[bar * 4 + q];
                if (note < 0) continue;
                AddTone(b, barStart + q * beat, beat * 0.85f, Freq(note), Wave.Square50, 0.1f, 2.5f, loop: true, vibrato: true);
            }

            // ударні
            for (int q = 0; q < 4; q++)
            {
                float t = barStart + q * beat;
                if (q % 2 == 0) AddKick(b, t);
                else AddSnare(b, t);
            }
            for (int e = 0; e < 8; e++)
                AddHat(b, barStart + e * beat / 2f, e % 2 == 1 ? 0.06f : 0.035f);
        }

        Normalize(b, 0.8f);
        return b;
    }

    static void AddKick(float[] b, float start)
    {
        float phase = 0f;
        int s0 = (int)(start * Rate), len = (int)(0.16f * Rate);
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            phase += 2f * Mathf.PI * Mathf.Lerp(130f, 45f, t / 0.16f) / Rate;
            b[(s0 + i) % b.Length] += Mathf.Sin(phase) * Mathf.Exp(-t * 22f) * 0.55f;
        }
    }

    static void AddSnare(float[] b, float start)
    {
        int s0 = (int)(start * Rate), len = (int)(0.14f * Rate);
        float hp = 0f, prev = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float n = Noise();
            hp = 0.6f * (hp + n - prev); // простий ВЧ-фільтр
            prev = n;
            float tone = Mathf.Sin(2f * Mathf.PI * 185f * t) * Mathf.Exp(-t * 30f);
            b[(s0 + i) % b.Length] += (hp * 0.22f + tone * 0.15f) * Mathf.Exp(-t * 24f);
        }
    }

    static void AddHat(float[] b, float start, float volume)
    {
        int s0 = (int)(start * Rate), len = (int)(0.035f * Rate);
        float hp = 0f, prev = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float n = Noise();
            hp = 0.85f * (hp + n - prev);
            prev = n;
            b[(s0 + i) % b.Length] += hp * volume * Mathf.Exp(-t * 90f);
        }
    }

    // ==================================================================
    // Синтез
    // ==================================================================

    enum Wave { Square50, Square25, Triangle, Sine }

    /// <summary>
    /// Додати ноту: start/len у секундах, експоненційне згасання decay, швидка атака.
    /// loop — хвіст, що виходить за кінець буфера, переноситься на початок (для безшовної музики).
    /// </summary>
    static void AddTone(float[] b, float start, float len, float freq, Wave wave, float volume, float decay,
                        bool loop = false, float bend = 0f, bool vibrato = false)
    {
        int s0 = (int)(start * Rate);
        int count = (int)(len * Rate);
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float f = freq * (1f + bend * t / len) * (vibrato ? 1f + Mathf.Sin(t * 34f) * 0.006f * Mathf.Clamp01(t * 6f) : 1f);
            phase += f / Rate;
            float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * decay) * Mathf.Clamp01((len - t) / 0.01f);
            float v;
            switch (wave)
            {
                case Wave.Square50: v = Square(phase, 0.5f); break;
                case Wave.Square25: v = Square(phase, 0.25f); break;
                case Wave.Triangle: v = Triangle(phase); break;
                default: v = Mathf.Sin(phase * 2f * Mathf.PI); break;
            }

            int idx = s0 + i;
            if (idx >= b.Length)
            {
                if (!loop) break;
                idx %= b.Length;
            }
            b[idx] += v * env * volume;
        }
    }

    static float Square(float phase, float duty) => (phase - Mathf.Floor(phase)) < duty ? 1f : -1f;
    static float Triangle(float phase)
    {
        float p = phase - Mathf.Floor(phase);
        return 4f * Mathf.Abs(p - 0.5f) - 1f;
    }
    static float Noise() => (float)(rnd.NextDouble() * 2.0 - 1.0);
    static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    static float SoftClip(float x) => (float)Math.Tanh(x);
    static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

    static void Normalize(float[] b, float peak)
    {
        float max = 0f;
        foreach (float v in b) max = Mathf.Max(max, Mathf.Abs(v));
        if (max <= 0f) return;
        float k = peak / max;
        for (int i = 0; i < b.Length; i++) b[i] *= k;
    }

    // ==================================================================
    // Файли
    // ==================================================================

    static void Write(string name, float[] samples)
    {
        using var stream = new FileStream($"{Folder}/{name}.wav", FileMode.Create);
        using var w = new BinaryWriter(stream);
        int dataBytes = samples.Length * 2;
        w.Write(new[] { 'R', 'I', 'F', 'F' });
        w.Write(36 + dataBytes);
        w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
        w.Write(16);
        w.Write((short)1);        // PCM
        w.Write((short)1);        // моно
        w.Write(Rate);
        w.Write(Rate * 2);        // байт за секунду
        w.Write((short)2);        // байт на семпл
        w.Write((short)16);       // біт на семпл
        w.Write(new[] { 'd', 'a', 't', 'a' });
        w.Write(dataBytes);
        foreach (float s in samples)
            w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * 32767f));
    }

    static void ConfigureImporter(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) return;
        bool isMusic = Path.GetFileName(path).StartsWith("music");
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = isMusic ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
        settings.quality = 0.7f;
        importer.defaultSampleSettings = settings;
        importer.forceToMono = true;
        importer.SaveAndReimport();
    }

    static void BuildLibrary()
    {
        var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
        bool isNew = library == null;
        if (isNew) library = ScriptableObject.CreateInstance<SoundLibrary>();

        AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{name}.wav");
        SoundLibrary.Entry E(Sfx id, string file, float volume)
        {
            // зберігаємо гучність, яку користувач уже підкрутив в інспекторі
            SoundLibrary.Entry old = library.Get(id);
            return new SoundLibrary.Entry { id = id, clip = Clip(file), volume = old != null ? old.volume : volume };
        }

        library.music = Clip("music_loop");
        library.effects = new[]
        {
            E(Sfx.Click, "sfx_click", 0.5f),
            E(Sfx.BombPlace, "sfx_bomb_place", 0.7f),
            E(Sfx.Explosion, "sfx_explosion", 1f),
            E(Sfx.PowerUp, "sfx_powerup", 0.7f),
            E(Sfx.EnemyDeath, "sfx_enemy_death", 0.8f),
            E(Sfx.PlayerDeath, "sfx_player_death", 0.9f),
            E(Sfx.Win, "sfx_win", 0.9f),
            E(Sfx.Lose, "sfx_lose", 0.9f)
        };

        if (isNew) AssetDatabase.CreateAsset(library, LibraryPath);
        else EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }
}
