using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Малює рівень, що редагується: плитки підлоги, блоки (з текстур BlockLibrary)
/// і моделі гравця, ворогів та дверей — ті самі, що в грі, але без логіки.
/// Оновлює лише змінену клітинку; при зміні розміру чи підлоги — все поле.
/// Клітинка (x, y) лежить у світі в точці (x, 0, y).
/// </summary>
public class EditorGridView : MonoBehaviour
{
    [Tooltip("Меш куба для блоків і плиток (BlockCube).")]
    public Mesh blockMesh;

    [Header("Моделі об'єктів (логіка з копій прибирається)")]
    public GameObject playerPrefab;
    public GameObject wanderEnemyPrefab;
    public GameObject chaserEnemyPrefab;
    public GameObject spikyEnemyPrefab;
    public GameObject exitDoorPrefab;

    [Header("Позначка схованого виходу (на верхній грані блока)")]
    public Material exitBadgeMaterial;
    public Material exitDoorwayMaterial;

    [Header("Підсвітка клітинки під курсором")]
    public Material hoverMaterial;
    public Material eraseHoverMaterial;

    [Tooltip("Проміжок між плитками підлоги — щоб було видно сітку.")]
    [Range(0f, 0.2f)] public float tileGap = 0.05f;

    EditorLevel level;
    Transform floorRoot, cellRoot, templateRoot;
    GameObject[,] cellObjects;
    readonly Dictionary<GameObject, GameObject> templates = new Dictionary<GameObject, GameObject>();
    Transform hover;
    Renderer[] hoverRenderers;

    public EditorLevel Level => level;

    public static Vector3 CellToWorld(Vector2Int c) => new Vector3(c.x, 0f, c.y);
    public static Vector2Int WorldToCell(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z));

    void Awake()
    {
        templateRoot = new GameObject("Templates").transform;
        templateRoot.SetParent(transform, false);
        templateRoot.gameObject.SetActive(false);
        CreateHover();
    }

    public void Bind(EditorLevel newLevel)
    {
        if (level != null)
        {
            level.CellChanged -= RebuildCell;
            level.Rebuilt -= RebuildAll;
        }
        level = newLevel;
        level.CellChanged += RebuildCell;
        level.Rebuilt += RebuildAll;
        RebuildAll();
    }

    void OnDestroy()
    {
        if (level == null) return;
        level.CellChanged -= RebuildCell;
        level.Rebuilt -= RebuildAll;
    }

    /// <summary>Перемалювати все (наприклад, після додавання нових текстур).</summary>
    public void RebuildAll()
    {
        if (floorRoot != null) Destroy(floorRoot.gameObject);
        if (cellRoot != null) Destroy(cellRoot.gameObject);

        floorRoot = new GameObject("Floor").transform;
        floorRoot.SetParent(transform, false);
        cellRoot = new GameObject("Cells").transform;
        cellRoot.SetParent(transform, false);
        cellObjects = new GameObject[level.Width, level.Height];

        Material floorA = BlockLibrary.GetMaterial(BlockCategory.Floor, level.FloorA);
        Material floorB = string.IsNullOrEmpty(level.FloorB) ? floorA : BlockLibrary.GetMaterial(BlockCategory.Floor, level.FloorB);
        float size = 1f - tileGap;

        for (int x = 0; x < level.Width; x++)
        for (int y = 0; y < level.Height; y++)
        {
            GameObject tile = CreateBox($"Tile_{x}_{y}", (x + y) % 2 == 0 ? floorA : floorB,
                CellToWorld(new Vector2Int(x, y)) + Vector3.down * 0.05f, new Vector3(size, 0.1f, size));
            tile.transform.SetParent(floorRoot, true);
            RebuildCell(new Vector2Int(x, y));
        }
    }

    void RebuildCell(Vector2Int c)
    {
        if (cellObjects == null || !level.InBounds(c)) return;
        if (cellObjects[c.x, c.y] != null) Destroy(cellObjects[c.x, c.y]);
        cellObjects[c.x, c.y] = CreateCellObject(c, level.Get(c));
    }

    GameObject CreateCellObject(Vector2Int c, EditorCell cell)
    {
        Vector3 pos = CellToWorld(c);
        GameObject go;
        switch (cell.kind)
        {
            case EditorCellKind.Wall:
                go = CreateBox("Wall", BlockLibrary.GetMaterial(BlockCategory.Wall, cell.block), pos + Vector3.up * 0.5f, Vector3.one);
                BlockShape.AddWallCap(go.transform);
                break;
            case EditorCellKind.Breakable:
                go = CreateBox("Breakable", BlockLibrary.GetMaterial(BlockCategory.Breakable, cell.block), pos + Vector3.up * 0.5f, Vector3.one);
                BlockShape.ShapeBreakable(go.transform);
                break;
            case EditorCellKind.Exit when !cell.IsHiddenExit:
                // відкритий вихід — портал на підлозі, як у грі
                go = new GameObject("Exit");
                if (exitDoorPrefab != null) AddModel(go.transform, exitDoorPrefab, pos);
                else AddExitBadge(go.transform, pos - Vector3.up * (BlockShape.BreakableTop - 0.02f));
                break;
            case EditorCellKind.Exit:
                // як у грі: звичайний зламний блок, а вихід під ним; зверху — позначка дверей,
                // щоб у редакторі було видно, під яким блоком він схований
                go = CreateBox("HiddenExit", BlockLibrary.GetMaterial(BlockCategory.Breakable, cell.block), pos + Vector3.up * 0.5f, Vector3.one);
                BlockShape.ShapeBreakable(go.transform);
                AddExitBadge(go.transform, pos);
                break;
            case EditorCellKind.Spawn:
                go = new GameObject("Spawn");
                AddModel(go.transform, playerPrefab, pos);
                break;
            case EditorCellKind.Enemy:
                go = new GameObject("Enemy_" + cell.enemy);
                AddModel(go.transform, cell.enemy == EnemyTypes.Chaser ? chaserEnemyPrefab
                                     : cell.enemy == EnemyTypes.Spiky && spikyEnemyPrefab != null ? spikyEnemyPrefab
                                     : wanderEnemyPrefab, pos);
                break;
            default:
                return null;
        }
        go.name = $"{go.name}_{c.x}_{c.y}";
        go.transform.SetParent(cellRoot, true);
        return go;
    }

    /// <summary>Зелена плашка з темним дверним прорізом на верхній грані блока.</summary>
    void AddExitBadge(Transform parent, Vector3 cellPos)
    {
        Vector3 top = cellPos + Vector3.up * BlockShape.BreakableTop;
        CreateBox("ExitBadge", exitBadgeMaterial, top + Vector3.up * 0.012f, new Vector3(0.46f, 0.024f, 0.46f)).transform.SetParent(parent, true);
        CreateBox("Doorway", exitDoorwayMaterial, top + new Vector3(0f, 0.03f, -0.025f), new Vector3(0.17f, 0.02f, 0.25f)).transform.SetParent(parent, true);
        CreateBox("DoorArch", exitDoorwayMaterial, top + new Vector3(0f, 0.03f, 0.11f), new Vector3(0.11f, 0.02f, 0.05f)).transform.SetParent(parent, true);
    }

    GameObject CreateBox(string name, Material material, Vector3 position, Vector3 scale)
    {
        var go = new GameObject(name);
        go.transform.SetPositionAndRotation(position, Quaternion.identity);
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = blockMesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    void AddModel(Transform parent, GameObject prefab, Vector3 position)
    {
        if (prefab == null) return;
        GameObject model = Instantiate(Template(prefab), position, Quaternion.identity, parent);
        model.SetActive(true);
    }

    /// <summary>Копія префаба без скриптів (лише моделька), створюється один раз.</summary>
    GameObject Template(GameObject prefab)
    {
        if (templates.TryGetValue(prefab, out GameObject t)) return t;

        t = Instantiate(prefab, templateRoot); // батько неактивний — Awake/OnEnable скриптів не викликаються
        StripScripts(t);
        foreach (Transform child in t.GetComponentsInChildren<Transform>(true))
            if (child.name == "Glow") child.gameObject.SetActive(false); // світіння відчинених дверей
        t.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // обличчям до камери (вниз по екрану)
        templates[prefab] = t;
        return t;
    }

    /// <summary>
    /// Прибрати всі скрипти. Видаляємо у зворотному порядку (спершу ті, що додані пізніше й залежать
    /// від інших через RequireComponent), кількома проходами — інакше Unity відмовляється видаляти
    /// компонент, від якого залежить інший.
    /// </summary>
    static void StripScripts(GameObject root)
    {
        for (int pass = 0; pass < 8; pass++)
        {
            bool any = false;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                MonoBehaviour[] scripts = t.GetComponents<MonoBehaviour>();
                for (int i = scripts.Length - 1; i >= 0; i--)
                {
                    if (scripts[i] == null || IsRequiredByOthers(scripts[i])) continue;
                    DestroyImmediate(scripts[i]);
                    any = true;
                }
            }
            if (!any) break;
        }
    }

    static bool IsRequiredByOthers(Component component)
    {
        foreach (Component other in component.GetComponents<Component>())
        {
            if (other == component || other == null) continue;
            foreach (RequireComponent req in other.GetType().GetCustomAttributes(typeof(RequireComponent), true))
                if (Requires(req, component.GetType())) return true;
        }
        return false;
    }

    static bool Requires(RequireComponent req, System.Type type) =>
        (req.m_Type0 != null && req.m_Type0.IsAssignableFrom(type)) ||
        (req.m_Type1 != null && req.m_Type1.IsAssignableFrom(type)) ||
        (req.m_Type2 != null && req.m_Type2.IsAssignableFrom(type));

    // ------------------------------------------------------------------
    // Підсвітка
    // ------------------------------------------------------------------

    void CreateHover()
    {
        hover = new GameObject("Hover").transform;
        hover.SetParent(transform, false);
        const float thickness = 0.06f, len = 1f;
        Vector3[] positions = { new Vector3(0, 0, 0.5f), new Vector3(0, 0, -0.5f), new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 0, 0) };
        Vector3[] scales = { new Vector3(len, 0.04f, thickness), new Vector3(len, 0.04f, thickness), new Vector3(thickness, 0.04f, len), new Vector3(thickness, 0.04f, len) };
        hoverRenderers = new Renderer[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject edge = CreateBox("Edge", hoverMaterial, Vector3.zero, scales[i]);
            edge.transform.SetParent(hover, false);
            edge.transform.localPosition = positions[i];
            hoverRenderers[i] = edge.GetComponent<Renderer>();
        }
        hover.gameObject.SetActive(false);
    }

    /// <summary>Показати рамку над клітинкою (null — сховати). erase — червона рамка гумки.</summary>
    public void SetHover(Vector2Int? cell, bool erase)
    {
        bool show = cell.HasValue && level != null && level.InBounds(cell.Value);
        hover.gameObject.SetActive(show);
        if (!show) return;

        EditorCell content = level.Get(cell.Value);
        float height = content.kind == EditorCellKind.Wall ? 1f + BlockShape.CapHeight + 0.06f
                     : content.kind == EditorCellKind.Breakable || content.IsHiddenExit ? BlockShape.BreakableTop + 0.06f : 0.14f;
        hover.position = CellToWorld(cell.Value) + Vector3.up * height;
        Material m = erase ? eraseHoverMaterial : hoverMaterial;
        foreach (Renderer r in hoverRenderers)
            if (r.sharedMaterial != m) r.sharedMaterial = m;
    }
}
