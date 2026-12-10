using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Читає рівень з JSON і будує його на GridManager.
/// Звідки рівень: LevelSession (обраний у меню або тестова гра з редактора),
/// а якщо його немає (сцену відкрили напряму) — levelFile з інспектора.
/// Вигляд блоків береться з BlockLibrary за id у полі "material".
/// </summary>
public class LevelLoader : MonoBehaviour
{
    /// <summary>Точка появи ворога: клітинка + тип ("wander", "chaser").</summary>
    public struct EnemySpawn
    {
        public Vector2Int cell;
        public string type;
    }

    public GridManager grid;

    [Tooltip("Рівень за замовчуванням — якщо сцену гри відкрили напряму, без вибору рівня.")]
    public TextAsset levelFile;

    [Header("Префаби (по одному на тип)")]
    public GameObject wallPrefab;
    public GameObject breakablePrefab;
    [Tooltip("Висота над підлогою (0.5 — куб 1×1×1 стоїть на підлозі).")]
    public float heightOffset = 0.5f;

    /// <summary>Назва завантаженого рівня.</summary>
    public string LevelName { get; private set; }

    /// <summary>Точки старту гравців ('Spawn' у legend), у координатах сітки.</summary>
    public List<Vector2Int> PlayerSpawns { get; } = new List<Vector2Int>();

    /// <summary>Точка старту гравця в цій партії: випадкова з PlayerSpawns (обирається при кожному завантаженні).</summary>
    public Vector2Int ChosenSpawn { get; private set; }

    /// <summary>Точки появи ворогів ('Enemy' у legend).</summary>
    public List<EnemySpawn> EnemySpawns { get; } = new List<EnemySpawn>();

    /// <summary>Клітинка, де під блоком сховані двері-вихід.</summary>
    public Vector2Int ExitCell { get; private set; }

    /// <summary>Чи є на рівні двері (потрібен хоча б один зламний блок).</summary>
    public bool HasExit { get; private set; }

    /// <summary>Ліміт часу рівня в секундах (0 — не задано в JSON).</summary>
    public float TimeLimit { get; private set; }

    /// <summary>Чи прилітає на цей рівень літаючий бомбардувальник (у JSON — noFlyingBomber).</summary>
    public bool FlyingBomber { get; private set; } = true;

    /// <summary>Рівень побудовано (викликається в кінці Load). Тут підписуються спавнери.</summary>
    public event Action Loaded;

    /// <summary>Чи рівень уже завантажено хоча б раз.</summary>
    public bool IsLoaded { get; private set; }

    void Start()
    {
        if (grid == null) grid = GridManager.Instance;

        if (LevelSession.HasLevel) Load(LevelSession.Json, LevelSession.Name);
        else if (levelFile != null) Load(levelFile.text, levelFile.name);
        else Debug.LogError("LevelLoader: немає рівня — ні в LevelSession, ні в levelFile.", this);
    }

    public void Load(string json, string fallbackName = null)
    {
        LevelData data = LevelPreview.Parse(json, out string error);
        if (data == null)
        {
            // сюди некоректний рівень потрапити не мав би (меню й редактор його не пропускають),
            // але якщо потрапив — не лишаємо гравця в порожній сцені, а повертаємо назад
            Debug.LogError("LevelLoader: рівень не завантажено — " + error, this);
            if (Application.isPlaying && LevelSession.HasLevel) SceneFlow.ExitFromGame();
            return;
        }

        LevelName = string.IsNullOrEmpty(data.name) ? fallbackName : data.name;

        // підлога
        Material floorA = FloorMaterial(data.floor, 0);
        Material floorB = FloorMaterial(data.floor, 1);
        grid.Init(data.Width, data.Height, floorA, floorB);

        // об'єкти
        PlayerSpawns.Clear();
        EnemySpawns.Clear();
        HasExit = false;
        TimeLimit = data.timeLimit;
        FlyingBomber = !data.noFlyingBomber;
        var breakables = new List<Vector2Int>();

        for (int x = 0; x < data.Width; x++)
        for (int y = 0; y < data.Height; y++)
        {
            char c = data.GetChar(x, y);
            if (c == '.' || c == ' ') continue;

            LevelData.LegendEntry entry = data.Find(c);
            if (entry == null)
            {
                Debug.LogWarning($"LevelLoader: символу '{c}' немає в legend ({x}, {y}).", this);
                continue;
            }

            var cell = new Vector2Int(x, y);
            switch (entry.type)
            {
                case LevelData.Types.Wall:
                    Spawn(cell, CellType.Wall, wallPrefab, BlockCategory.Wall, entry.material);
                    break;
                case LevelData.Types.Breakable:
                    Spawn(cell, CellType.Breakable, breakablePrefab, BlockCategory.Breakable, entry.material);
                    breakables.Add(cell);
                    break;
                case LevelData.Types.Exit: // вихід: з material — схований під зламним блоком, без — відкритий
                    if (!string.IsNullOrEmpty(entry.material))
                        Spawn(cell, CellType.Breakable, breakablePrefab, BlockCategory.Breakable, entry.material);
                    ExitCell = cell;
                    HasExit = true;
                    break;
                case LevelData.Types.Spawn:
                    PlayerSpawns.Add(cell);
                    break;
                case LevelData.Types.Enemy:
                    EnemySpawns.Add(new EnemySpawn { cell = cell, type = EnemyTypes.Normalize(entry.enemy) });
                    break;
                default:
                    Debug.LogWarning($"LevelLoader: невідомий type \"{entry.type}\" у символа '{c}'.", this);
                    break;
            }
        }

        // кілька точок 'P' — гравець з'являється на випадковій з них
        ChosenSpawn = PlayerSpawns.Count > 0 ? PlayerSpawns[UnityEngine.Random.Range(0, PlayerSpawns.Count)] : Vector2Int.zero;

        // вихід не заданий — ховаємо під випадковий зламний блок, до якого можна дійти від старту
        if (!HasExit && breakables.Count > 0)
        {
            List<Vector2Int> reachable = ReachableFrom(ChosenSpawn, breakables);
            List<Vector2Int> pool = reachable.Count > 0 ? reachable : breakables;
            ExitCell = pool[UnityEngine.Random.Range(0, pool.Count)];
            HasExit = true;
        }
        if (!HasExit)
            Debug.LogWarning("LevelLoader: на рівні немає ні виходу, ні зламних блоків — нема де сховати двері.", this);

        IsLoaded = true;
        Loaded?.Invoke();
    }

    void Spawn(Vector2Int cell, CellType type, GameObject prefab, BlockCategory category, string blockId)
    {
        GameObject obj = grid.Place(cell.x, cell.y, type, prefab, heightOffset * grid.cellSize);
        if (obj == null) return;

        Material mat = BlockLibrary.GetMaterial(category, blockId);
        if (mat != null) obj.GetComponentInChildren<Renderer>().sharedMaterial = mat;

        // форма підказує, що можна ламати: зламні — окремі менші блоки, стіни — суцільні з кришкою
        if (type == CellType.Breakable) BlockShape.ShapeBreakable(obj.transform);
        else if (type == CellType.Wall) BlockShape.AddWallCap(obj.transform);
        if (!string.IsNullOrEmpty(blockId) && BlockLibrary.Find(category, blockId) == null)
            Debug.LogWarning($"LevelLoader: блока \"{blockId}\" немає в теці {BlockLibrary.FolderName(category)} — використано стандартний.", this);
    }

    /// <summary>Які з клітинок candidates досяжні від start (BFS; стіни непрохідні, зламні блоки — прохідні, їх можна підірвати).</summary>
    List<Vector2Int> ReachableFrom(Vector2Int start, List<Vector2Int> candidates)
    {
        var visited = new HashSet<Vector2Int> { start };
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (queue.Count > 0)
        {
            Vector2Int c = queue.Dequeue();
            foreach (Vector2Int d in dirs)
            {
                Vector2Int n = c + d;
                if (visited.Contains(n) || !grid.InBounds(n) || grid.GetCell(n) == CellType.Wall) continue;
                visited.Add(n);
                queue.Enqueue(n);
            }
        }
        return candidates.FindAll(visited.Contains);
    }

    static Material FloorMaterial(string[] ids, int index)
    {
        if (ids == null || ids.Length == 0) return null;
        string id = index < ids.Length ? ids[index] : ids[0];
        return BlockLibrary.GetMaterial(BlockCategory.Floor, id);
    }
}
