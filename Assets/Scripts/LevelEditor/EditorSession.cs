using UnityEngine;

/// <summary>
/// Стан редактора, що переживає перехід у тестову гру й назад: рівень, історія Undo/Redo,
/// вибраний пензель, ім'я файлу і положення камери. Сцена редактора після повернення
/// з Test Play бере все звідси, тож гравець потрапляє рівно в той самий стан.
/// Скидається, коли редактор відкривають з головного меню.
/// </summary>
public static class EditorSession
{
    public static EditorLevel Level { get; private set; }
    public static CommandHistory History { get; private set; }

    /// <summary>Чим малюємо (EditorCell.Empty — гумка).</summary>
    public static EditorCell Brush = EditorCell.Empty;

    /// <summary>Ім'я файлу в UserLevels, з яким рівень востаннє зберігали/відкривали (null — ще не збережений).</summary>
    public static string FileName;

    /// <summary>Revision історії на момент останнього збереження — щоб знати про незбережені зміни.</summary>
    public static int SavedRevision;

    public static bool HasCamera;
    public static Vector3 CameraPosition;
    public static float CameraZoom;

    public static bool IsDirty => History != null && History.Revision != SavedRevision;

    /// <summary>Скидання на початку кожного запуску гри: у проєкті вимкнено Domain Reload, тож статичні поля
    /// інакше переживають вихід із Play mode разом із посиланнями на вже знищені об'єкти.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Reset();
        Brush = EditorCell.Empty;
    }

    /// <summary>Почати з нуля (відкриття редактора з головного меню).</summary>
    public static void Reset()
    {
        Level = null;
        History = null;
        FileName = null;
        HasCamera = false;
    }

    /// <summary>Створити новий рівень, якщо сесія порожня.</summary>
    public static void EnsureStarted()
    {
        if (Level != null) return;
        NewLevel(EditorLevel.CreateDefault());
    }

    /// <summary>Замінити рівень (New / Load): історія починається заново.</summary>
    public static void NewLevel(EditorLevel level, string fileName = null)
    {
        Level = level;
        History = new CommandHistory();
        FileName = fileName;
        SavedRevision = History.Revision;
        HasCamera = false;
        if (Brush.kind == EditorCellKind.Empty && Brush.block == null)
            Brush = EditorCell.Wall(BlockLibrary.Default(BlockCategory.Wall)?.Id);
    }

    public static void MarkSaved(string fileName)
    {
        FileName = fileName;
        SavedRevision = History.Revision;
    }
}
