using UnityEngine;

/// <summary>
/// Логічна сітка мапи + візуальна підлога-шахівниця.
/// Сітка лежить у площині XZ, клітинка (0,0) — у позиції цього об'єкта.
/// Координата клітинки (x, y): x іде вздовж світової X, y — вздовж світової Z.
/// </summary>
public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [Header("Розмір сітки (перезаписується з JSON під час Init)")]
    [Min(1)] public int width = 15;   // в редакторі впливає лише на гізмо-превʼю
    [Min(1)] public int height = 15;
    [Min(0.1f)] public float cellSize = 1f;

    [Header("Підлога")]
    [Tooltip("Префаб плитки. Якщо порожньо — створюється плаский куб.")]
    public GameObject floorPrefab;
    [Tooltip("Товщина плитки (для автостворених кубів). Верх плитки завжди на y = 0.")]
    public float floorThickness = 0.1f;
    public Material floorMaterialA;
    public Material floorMaterialB;

    private CellType[,] cells;
    private GameObject[,] occupants;   // об'єкт, що стоїть у клітинці (стіна, блок, бомба)
    private Transform floorRoot;

    /// <summary>
    /// Лічильник змін поля: зростає щоразу, коли змінюється тип будь-якої клітинки
    /// (поставили бомбу, зруйнували блок, перебудували рівень). Шукачі шляху порівнюють
    /// його зі своїм, щоб перераховувати маршрут лише тоді, коли поле справді змінилось.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Поле змінилось (див. Version).</summary>
    public event System.Action Changed;

    void MarkChanged()
    {
        Version++;
        Changed?.Invoke();
    }

    // ------------------------------------------------------------------
    // Життєвий цикл
    // ------------------------------------------------------------------

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("На сцені більше одного GridManager — зайвий видалено.", this);
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Створити (або перестворити) порожню сітку заданого розміру з підлогою.
    /// Викликається LevelLoader'ом після читання JSON.
    /// Матеріали підлоги необов'язкові: null — беруться floorMaterialA/B з інспектора.
    /// </summary>
    public void Init(int newWidth, int newHeight, Material floorA = null, Material floorB = null)
    {
        ClearAll();

        width = Mathf.Max(1, newWidth);
        height = Mathf.Max(1, newHeight);

        cells = new CellType[width, height];
        occupants = new GameObject[width, height];
        // немає матеріалів з JSON — беремо з інспектора; один матеріал — вся підлога однакова
        if (floorA == null) { floorA = floorMaterialA; floorB = floorMaterialB; }
        else if (floorB == null) floorB = floorA;
        BuildFloor(floorA, floorB);
        MarkChanged();
    }

    /// <summary>Чи сітка вже створена (Init був викликаний).</summary>
    public bool IsBuilt => cells != null;

    /// <summary>Знищити всі об'єкти в клітинках і підлогу.</summary>
    void ClearAll()
    {
        if (occupants != null)
            foreach (var go in occupants)
                if (go != null) Destroy(go);

        if (floorRoot != null) Destroy(floorRoot.gameObject);

        cells = null;
        occupants = null;
        floorRoot = null;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------------
    // Перетворення координат
    // ------------------------------------------------------------------

    /// <summary>Центр клітинки у світових координатах (на рівні підлоги, y = позиція GridManager).</summary>
    public Vector3 GridToWorld(int x, int y)
    {
        return transform.position + new Vector3(x * cellSize, 0f, y * cellSize);
    }

    public Vector3 GridToWorld(Vector2Int cell) => GridToWorld(cell.x, cell.y);

    /// <summary>Клітинка, в яку потрапляє світова точка (найближчий центр).</summary>
    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        Vector3 local = worldPos - transform.position;
        return new Vector2Int(
            Mathf.RoundToInt(local.x / cellSize),
            Mathf.RoundToInt(local.z / cellSize));
    }

    /// <summary>Центр мапи у світі — зручно для камери.</summary>
    public Vector3 Center => transform.position +
        new Vector3((width - 1) * cellSize * 0.5f, 0f, (height - 1) * cellSize * 0.5f);

    public bool InBounds(int x, int y) => cells != null && x >= 0 && y >= 0 && x < width && y < height;
    public bool InBounds(Vector2Int c) => InBounds(c.x, c.y);

    // ------------------------------------------------------------------
    // Робота з клітинками
    // ------------------------------------------------------------------

    /// <summary>Тип клітинки. За межами мапи повертає Wall, щоб ніщо туди не виходило.</summary>
    public CellType GetCell(int x, int y) => InBounds(x, y) ? cells[x, y] : CellType.Wall;
    public CellType GetCell(Vector2Int c) => GetCell(c.x, c.y);

    public bool IsWalkable(int x, int y) => GetCell(x, y) == CellType.Empty;
    public bool IsWalkable(Vector2Int c) => IsWalkable(c.x, c.y);

    public GameObject GetOccupant(int x, int y) => InBounds(x, y) ? occupants[x, y] : null;

    /// <summary>
    /// Поставити в клітинку об'єкт заданого типу.
    /// prefab може бути null — тоді змінюється лише логічний тип.
    /// Повертає створений об'єкт (або null).
    /// </summary>
    public GameObject Place(int x, int y, CellType type, GameObject prefab = null, float heightOffset = 0f)
    {
        if (!InBounds(x, y)) return null;

        Clear(x, y);
        cells[x, y] = type;

        if (prefab != null)
        {
            Vector3 pos = GridToWorld(x, y) + Vector3.up * heightOffset;
            occupants[x, y] = Instantiate(prefab, pos, Quaternion.identity, transform);
        }
        if (type != CellType.Empty) MarkChanged();
        return occupants[x, y];
    }

    /// <summary>Зламний блок зруйновано (з цієї клітинки можуть випасти бонуси, під нею — двері).</summary>
    public event System.Action<Vector2Int> BlockDestroyed;

    /// <summary>Зламний блок от-от зникне (об'єкт блока ще існує — можна взяти його матеріал для уламків).</summary>
    public event System.Action<Vector2Int, GameObject> BlockBreaking;

    /// <summary>
    /// Зруйнувати зламний блок у клітинці. Інші типи не чіпає.
    /// Повертає true, якщо блок справді зруйновано.
    /// </summary>
    public bool DestroyBlock(int x, int y)
    {
        if (GetCell(x, y) != CellType.Breakable) return false;

        BlockBreaking?.Invoke(new Vector2Int(x, y), occupants[x, y]);
        Clear(x, y);
        BlockDestroyed?.Invoke(new Vector2Int(x, y));
        return true;
    }

    /// <summary>Звільнити клітинку і знищити об'єкт у ній.</summary>
    public void Clear(int x, int y)
    {
        if (!InBounds(x, y)) return;

        bool wasEmpty = cells[x, y] == CellType.Empty;
        if (occupants[x, y] != null) Destroy(occupants[x, y]);
        occupants[x, y] = null;
        cells[x, y] = CellType.Empty;
        if (!wasEmpty) MarkChanged();
    }

    // ------------------------------------------------------------------
    // Підлога
    // ------------------------------------------------------------------

    void BuildFloor(Material matA, Material matB)
    {
        floorRoot = new GameObject("Floor").transform;
        floorRoot.SetParent(transform, false);

        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
        {
            GameObject tile = CreateFloorTile();
            tile.name = $"Tile_{x}_{y}";
            tile.transform.SetParent(floorRoot, false);
            tile.transform.position = GridToWorld(x, y) + Vector3.down * (floorThickness * 0.5f);

            Material mat = (x + y) % 2 == 0 ? matA : matB;
            if (mat != null) tile.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }

    GameObject CreateFloorTile()
    {
        if (floorPrefab != null)
            return Instantiate(floorPrefab);

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.localScale = new Vector3(cellSize, floorThickness, cellSize);
        return cube;
    }

    // ------------------------------------------------------------------
    // Візуалізація в редакторі (видно навіть без Play)
    // ------------------------------------------------------------------

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 1f, 1f, 0.35f);
        Vector3 size = new Vector3(cellSize, 0f, cellSize);

        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
            Gizmos.DrawWireCube(GridToWorld(x, y), size);

        // клітинка (0,0) — щоб бачити, де початок
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(GridToWorld(0, 0), size * 0.8f);
    }
}
