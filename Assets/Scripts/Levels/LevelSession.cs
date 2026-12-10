/// <summary>
/// Який рівень грати: передається між сценами (меню / редактор → гра).
/// Якщо рівень не задано (сцену гри відкрили напряму), LevelLoader бере свій levelFile.
/// </summary>
public static class LevelSession
{
    /// <summary>JSON рівня (формат LevelData).</summary>
    public static string Json { get; private set; }

    /// <summary>Назва рівня для показу.</summary>
    public static string Name { get; private set; }

    /// <summary>Гра запущена з редактора (Test Play) — після неї повертаємось у редактор.</summary>
    public static bool IsTestPlay { get; private set; }

    public static bool HasLevel => !string.IsNullOrEmpty(Json);

    /// <summary>Скидання на початку кожного запуску гри: у проєкті вимкнено Domain Reload, тож статичні поля
    /// інакше переживають вихід із Play mode разом із посиланнями на вже знищені об'єкти.</summary>
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Clear();

    public static void Set(string name, string json, bool testPlay)
    {
        Name = name;
        Json = json;
        IsTestPlay = testPlay;
    }

    public static void Clear()
    {
        Name = null;
        Json = null;
        IsTestPlay = false;
    }
}
