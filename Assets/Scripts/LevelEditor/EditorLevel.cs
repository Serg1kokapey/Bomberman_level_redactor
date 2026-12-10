using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>Що стоїть у клітинці рівня в редакторі.</summary>
public enum EditorCellKind
{
    Empty,
    Wall,       // незламна стіна (block — id з BlockLibrary, категорія Wall)
    Breakable,  // зламний блок (block — id, категорія Breakable)
    Exit,       // вихід: block порожній — відкритий вихід на підлозі; block = id зламного блока — вихід схований під ним
    Spawn,      // точка старту гравця
    Enemy       // ворог (enemy — тип з EnemyTypes)
}

/// <summary>Вміст однієї клітинки. Також служить «пензлем» редактора.</summary>
[Serializable]
public struct EditorCell : IEquatable<EditorCell>
{
    public EditorCellKind kind;
    public string block;
    public string enemy;

    public static EditorCell Empty => default;
    public static EditorCell Wall(string id) => new EditorCell { kind = EditorCellKind.Wall, block = id };
    public static EditorCell Breakable(string id) => new EditorCell { kind = EditorCellKind.Breakable, block = id };
    public static EditorCell Exit(string id) => new EditorCell { kind = EditorCellKind.Exit, block = string.IsNullOrEmpty(id) ? null : id };

    /// <summary>Вихід схований під зламним блоком.</summary>
    public bool IsHiddenExit => kind == EditorCellKind.Exit && !string.IsNullOrEmpty(block);
    public static EditorCell Spawn() => new EditorCell { kind = EditorCellKind.Spawn };
    public static EditorCell Enemy(string type) => new EditorCell { kind = EditorCellKind.Enemy, enemy = EnemyTypes.Normalize(type) };

    /// <summary>Чи можна крізь клітинку пройти (для валідації зламні блоки вважаються прохідними).</summary>
    public bool IsPassableForValidation => kind != EditorCellKind.Wall;

    public bool Equals(EditorCell other) =>
        kind == other.kind &&
        string.Equals(block ?? "", other.block ?? "", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(enemy ?? "", other.enemy ?? "", StringComparison.OrdinalIgnoreCase);

    public override bool Equals(object obj) => obj is EditorCell other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(kind, (block ?? "").ToLowerInvariant(), (enemy ?? "").ToLowerInvariant());
}

/// <summary>
/// Рівень, який редагується: розмір, клітинки, підлога, ліміт часу.
/// Сам по собі нічого не малює — EditorGridView слухає події й оновлює картинку.
/// Змінюється лише через команди (EditorCommands), щоб працювали Undo/Redo.
/// </summary>
public class EditorLevel
{
    public const int MinSize = 5;
    public const int MaxSize = 41;

    public string Name = "New level";
    public int TimeLimit = 180;
    /// <summary>Чи прилітає на рівень літаючий бомбардувальник.</summary>
    public bool FlyingBomber = true;
    public string FloorA;
    public string FloorB;

    EditorCell[,] cells;

    public int Width { get; private set; }
    public int Height { get; private set; }

    /// <summary>Змінилась одна клітинка.</summary>
    public event Action<Vector2Int> CellChanged;

    /// <summary>Змінилось усе одразу (розмір, підлога, новий рівень) — треба перемалювати повністю.</summary>
    public event Action Rebuilt;

    public EditorLevel(int width, int height)
    {
        Width = Mathf.Clamp(width, MinSize, MaxSize);
        Height = Mathf.Clamp(height, MinSize, MaxSize);
        cells = new EditorCell[Width, Height];
    }

    /// <summary>Новий рівень: порожнє поле в рамці зі стін.</summary>
    public static EditorLevel CreateDefault(int width = 15, int height = 13)
    {
        var level = new EditorLevel(width, height)
        {
            FloorA = BlockLibrary.Default(BlockCategory.Floor)?.Id,
            FloorB = BlockLibrary.Get(BlockCategory.Floor).Count > 1 ? BlockLibrary.Get(BlockCategory.Floor)[1].Id : null
        };
        level.FillBorder(EditorCell.Wall(BlockLibrary.Default(BlockCategory.Wall)?.Id));
        return level;
    }

    public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;

    public EditorCell Get(Vector2Int c) => InBounds(c) ? cells[c.x, c.y] : EditorCell.Wall(null);
    public EditorCell Get(int x, int y) => Get(new Vector2Int(x, y));

    /// <summary>Змінити клітинку (викликають команди).</summary>
    public void Set(Vector2Int c, EditorCell value)
    {
        if (!InBounds(c) || cells[c.x, c.y].Equals(value)) return;
        cells[c.x, c.y] = value;
        CellChanged?.Invoke(c);
    }

    /// <summary>Усі клітинки заданого типу.</summary>
    public List<Vector2Int> FindAll(EditorCellKind kind)
    {
        var result = new List<Vector2Int>();
        for (int x = 0; x < Width; x++)
        for (int y = 0; y < Height; y++)
            if (cells[x, y].kind == kind) result.Add(new Vector2Int(x, y));
        return result;
    }

    // ------------------------------------------------------------------
    // Цілі зміни (через команди)
    // ------------------------------------------------------------------

    /// <summary>Копія клітинок (для Undo великих змін).</summary>
    public EditorCell[,] Snapshot() => (EditorCell[,])cells.Clone();

    /// <summary>Відновити розмір і клітинки зі знімка.</summary>
    public void Restore(EditorCell[,] snapshot)
    {
        cells = (EditorCell[,])snapshot.Clone();
        Width = cells.GetLength(0);
        Height = cells.GetLength(1);
        Rebuilt?.Invoke();
    }

    /// <summary>Змінити розмір: вміст прив'язаний до лівого нижнього кута, зайве обрізається.</summary>
    public void Resize(int width, int height)
    {
        width = Mathf.Clamp(width, MinSize, MaxSize);
        height = Mathf.Clamp(height, MinSize, MaxSize);
        var resized = new EditorCell[width, height];
        for (int x = 0; x < Mathf.Min(width, Width); x++)
        for (int y = 0; y < Mathf.Min(height, Height); y++)
            resized[x, y] = cells[x, y];
        Restore(resized);
    }

    public void SetFloor(string a, string b)
    {
        FloorA = a;
        FloorB = b;
        Rebuilt?.Invoke();
    }

    void FillBorder(EditorCell wall)
    {
        for (int x = 0; x < Width; x++) { cells[x, 0] = wall; cells[x, Height - 1] = wall; }
        for (int y = 0; y < Height; y++) { cells[0, y] = wall; cells[Width - 1, y] = wall; }
    }

    // ------------------------------------------------------------------
    // Перетворення в / з формату гри (LevelData)
    // ------------------------------------------------------------------

    // запасні символи; «головні» (# B X P E C) — в кінці, щоб їх не займали інші варіанти блоків
    const string SymbolPool = "WSKFORTGHJLMNQUVYZ0123456789ADIabcdfghijkmnopqrstuvwxyz@$%&*+=-?!~^:;<>|/#BXPEC";

    /// <summary>Записати рівень у формат JSON гри; символи легенди підбираються автоматично.</summary>
    public LevelData ToLevelData()
    {
        var legend = new List<LevelData.LegendEntry>();
        var symbols = new Dictionary<string, char>();
        var used = new HashSet<char>();

        char SymbolFor(EditorCell cell)
        {
            string key = $"{cell.kind}|{(cell.block ?? "").ToLowerInvariant()}|{(cell.enemy ?? "").ToLowerInvariant()}";
            if (symbols.TryGetValue(key, out char existing)) return existing;

            char preferred = cell.kind switch
            {
                EditorCellKind.Wall => '#',
                EditorCellKind.Breakable => 'B',
                EditorCellKind.Exit => 'X',
                EditorCellKind.Spawn => 'P',
                EditorCellKind.Enemy => cell.enemy == EnemyTypes.Chaser ? 'C' : cell.enemy == EnemyTypes.Spiky ? 'Z' : 'E',
                _ => '?'
            };
            char symbol = used.Contains(preferred) ? NextFree(used) : preferred;
            used.Add(symbol);
            symbols[key] = symbol;

            legend.Add(new LevelData.LegendEntry
            {
                symbol = symbol.ToString(),
                type = cell.kind switch
                {
                    EditorCellKind.Wall => LevelData.Types.Wall,
                    EditorCellKind.Breakable => LevelData.Types.Breakable,
                    EditorCellKind.Exit => LevelData.Types.Exit,
                    EditorCellKind.Spawn => LevelData.Types.Spawn,
                    _ => LevelData.Types.Enemy
                },
                material = cell.kind is EditorCellKind.Wall or EditorCellKind.Breakable or EditorCellKind.Exit ? cell.block : null,
                enemy = cell.kind == EditorCellKind.Enemy ? cell.enemy : null
            });
            return symbol;
        }

        var rows = new string[Height];
        var sb = new StringBuilder(Width);
        for (int row = 0; row < Height; row++)
        {
            int y = Height - 1 - row; // перший рядок — верх мапи
            sb.Clear();
            for (int x = 0; x < Width; x++)
                sb.Append(cells[x, y].kind == EditorCellKind.Empty ? '.' : SymbolFor(cells[x, y]));
            rows[row] = sb.ToString();
        }

        var floor = new List<string>();
        if (!string.IsNullOrEmpty(FloorA)) floor.Add(FloorA);
        if (!string.IsNullOrEmpty(FloorB)) floor.Add(FloorB);

        return new LevelData
        {
            name = Name,
            floor = floor.ToArray(),
            timeLimit = TimeLimit,
            noFlyingBomber = !FlyingBomber,
            legend = legend.ToArray(),
            rows = rows
        };
    }

    public string ToJson() => JsonUtility.ToJson(ToLevelData(), true);

    /// <summary>Прочитати рівень гри в редактор.</summary>
    public static EditorLevel FromLevelData(LevelData data, string fallbackName)
    {
        var level = new EditorLevel(data.Width, data.Height)
        {
            Name = string.IsNullOrEmpty(data.name) ? fallbackName : data.name,
            TimeLimit = data.timeLimit > 0 ? data.timeLimit : 180,
            FlyingBomber = !data.noFlyingBomber,
            FloorA = data.floor != null && data.floor.Length > 0 ? data.floor[0] : BlockLibrary.Default(BlockCategory.Floor)?.Id,
            FloorB = data.floor != null && data.floor.Length > 1 ? data.floor[1] : null
        };

        // рівні з редактора обмежені розміром; зайве обрізаємо
        for (int x = 0; x < Mathf.Min(level.Width, data.Width); x++)
        for (int y = 0; y < Mathf.Min(level.Height, data.Height); y++)
        {
            char c = data.GetChar(x, y);
            if (c == '.' || c == ' ') continue;
            LevelData.LegendEntry e = data.Find(c);
            if (e == null) continue;

            level.cells[x, y] = e.type switch
            {
                LevelData.Types.Wall => EditorCell.Wall(e.material),
                LevelData.Types.Breakable => EditorCell.Breakable(e.material),
                LevelData.Types.Exit => EditorCell.Exit(e.material),
                LevelData.Types.Spawn => EditorCell.Spawn(),
                LevelData.Types.Enemy => EditorCell.Enemy(e.enemy),
                _ => EditorCell.Empty
            };
        }
        return level;
    }

    static char NextFree(HashSet<char> used)
    {
        foreach (char c in SymbolPool)
            if (!used.Contains(c)) return c;
        throw new InvalidOperationException("Too many different cell types for the level legend.");
    }
}
