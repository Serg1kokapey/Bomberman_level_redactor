using System;

/// <summary>
/// Типи ворогів, які можна розставити в рівні (поле "enemy" у legend JSON).
/// Префаб для кожного типу задається в EnemySpawner.
/// </summary>
public static class EnemyTypes
{
    /// <summary>Слайм: повільно й хаотично блукає (EnemyMovement).</summary>
    public const string Wander = "wander";

    /// <summary>Шипата черепаха: блукає, але якщо гравець підійшов близько — переслідує його (EnemyChaser з радіусом агресії).</summary>
    public const string Spiky = "spiky";

    /// <summary>Квітка: завжди переслідує гравця найкоротшим шляхом — A* з манхеттенською евристикою (EnemyChaser).</summary>
    public const string Chaser = "chaser";

    public static readonly string[] All = { Wander, Spiky, Chaser };

    /// <summary>Порожньо або невідомо → wander.</summary>
    public static string Normalize(string type)
    {
        if (string.IsNullOrWhiteSpace(type)) return Wander;
        foreach (string t in All)
            if (string.Equals(t, type.Trim(), StringComparison.OrdinalIgnoreCase)) return t;
        return Wander;
    }

    public static string DisplayName(string type) => Normalize(type) switch
    {
        Chaser => "Flower",
        Spiky => "Spiky turtle",
        _ => "Slime"
    };
}
