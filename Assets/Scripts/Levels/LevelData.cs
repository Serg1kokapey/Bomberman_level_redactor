using System;

/// <summary>
/// Структура JSON-файлу рівня (і вбудованих, і створених у редакторі).
///
/// {
///   "name": "Level 1",
///   "floor": ["grass", "dirt"],
///   "timeLimit": 180,
///   "legend": [
///     { "symbol": "#", "type": "Wall",      "material": "brick_wall" },
///     { "symbol": "B", "type": "Breakable", "material": "box" },
///     { "symbol": "X", "type": "Exit",      "material": "box" },
///     { "symbol": "P", "type": "Spawn" },
///     { "symbol": "E", "type": "Enemy" },
///     { "symbol": "C", "type": "Enemy",     "enemy": "chaser" }
///   ],
///   "rows": [
///     "#######",
///     "#P.BXE#",
///     "#######"
///   ]
/// }
///
/// floor     — два блоки підлоги для шахівниці (можна один). Немає — беруться з GridManager.
/// timeLimit — ліміт часу на рівень у секундах (необов'язково; 0 — береться з GameManager).
/// noFlyingBomber — true: на рівні не з'являється літаючий бомбардувальник (необов'язково; за замовчуванням він є).
/// legend    — що означає кожен символ:
///             type     = Wall, Breakable, Spawn (точка старту гравця), Enemy (точка появи ворога)
///                        або Exit (зламний блок, під яким сховані двері-вихід;
///                        якщо Exit немає — двері ховаються під випадковий Breakable);
///             material = id блока з BlockLibrary (ім'я файлу текстури без розширення);
///             enemy    = тип ворога: "wander" (слайм, за замовчуванням), "spiky" (черепаха: переслідує,
///                        коли гравець поруч) або "chaser" (квітка: завжди переслідує, шлях A*).
/// rows      — карта. Перший рядок = верх мапи. Рядки однакової довжини.
///             '.' і пробіл — порожні клітинки, їх у legend описувати не треба.
/// </summary>
[Serializable]
public class LevelData
{
    public string name;
    public string[] floor;
    public int timeLimit;
    public bool noFlyingBomber;
    public LegendEntry[] legend;
    public string[] rows;

    [Serializable]
    public class LegendEntry
    {
        public string symbol;
        public string type;
        public string material;
        public string enemy;
    }

    /// <summary>Типи клітинок у legend (поле type).</summary>
    public static class Types
    {
        public const string Wall = "Wall";
        public const string Breakable = "Breakable";
        public const string Exit = "Exit";
        public const string Spawn = "Spawn";
        public const string Enemy = "Enemy";
    }

    public int Width => rows[0].Length;
    public int Height => rows.Length;

    /// <summary>Символ у клітинці (x, y), де y = 0 — нижній рядок мапи.</summary>
    public char GetChar(int x, int y) => rows[Height - 1 - y][x];

    /// <summary>Запис легенди для символу, або null.</summary>
    public LegendEntry Find(char c)
    {
        if (legend == null) return null;
        foreach (var e in legend)
            if (!string.IsNullOrEmpty(e.symbol) && e.symbol[0] == c) return e;
        return null;
    }

    /// <summary>
    /// Перевірка вхідного файлу рівня, перш ніж його відкривати (меню, редактор, гра).
    /// null — все ок, інакше текст помилки. Захищає від зіпсованих або «чужих» файлів:
    /// порожня мапа, рядки різної довжини, розмір поза межами редактора.
    /// </summary>
    public string Validate()
    {
        if (rows == null || rows.Length == 0 || string.IsNullOrEmpty(rows[0]))
            return "The \"rows\" are missing or empty.";

        for (int i = 0; i < rows.Length; i++)
        {
            if (rows[i] == null) return $"Row {i} is empty.";
            if (rows[i].Length != rows[0].Length)
                return $"Row {i} has length {rows[i].Length}, but the first row has {rows[0].Length}.";
        }

        if (Width < EditorLevel.MinSize || Height < EditorLevel.MinSize ||
            Width > EditorLevel.MaxSize || Height > EditorLevel.MaxSize)
            return $"Map size {Width}×{Height} is outside the allowed {EditorLevel.MinSize}–{EditorLevel.MaxSize}.";

        return null;
    }
}
