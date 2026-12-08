using System.Collections;
using UnityEngine;

/// <summary>
/// Оточення арени: арена стоїть на скелястому острові посеред моря.
/// Будується під розмір завантаженого рівня (і вбудованого, і створеного в редакторі):
///  - бортик з трави навколо поля, під ним — скелі до самої води;
///  - море на весь горизонт з хвилями (шейдер Retro/PS1 Water);
///  - острівці навколо, деякі з деревами: кілька варіантів розташування, що змінюють один одного
///    кожні 30–40 с — старі занурюються під воду, нові піднімаються, камера легко трясеться;
///  - туман кольору неба, щоб вода плавно переходила в небо.
/// </summary>
public class ArenaBackdrop : MonoBehaviour
{
    public LevelLoader levelLoader;
    [Tooltip("Камера, якій виставити колір фону під туман.")]
    public Camera targetCamera;
    public Mesh blockMesh;

    [Header("Матеріали")]
    public Material cliffMaterial;
    public Material grassMaterial;
    public Material waterMaterial;
    public Material trunkMaterial;
    public Material leavesMaterial;

    [Header("Форма острова")]
    [Tooltip("Висота скель від поля до води.")]
    public float cliffHeight = 2.4f;
    [Tooltip("Ширина трав'янистого бортика навколо поля, у клітинках.")]
    [Range(1, 4)] public int ledgeWidth = 2;

    [Header("Море й острівці")]
    public float waterSize = 400f;
    [Tooltip("Розмір одного повтору текстури води в одиницях світу (і однієї клітинки сітки моря).")]
    public float waterTileSize = 4f;
    [Range(0, 30)] public int islets = 12;
    public int seed = 11;

    [Header("Зміна острівців")]
    [Tooltip("Скільки різних розташувань острівців чергуються.")]
    [Range(1, 6)] public int layoutCount = 3;
    [Tooltip("Кожні скільки секунд (від–до) острівці змінюються.")]
    public Vector2 layoutInterval = new Vector2(30f, 40f);
    [Tooltip("Скільки секунд триває заміна (занурення старих і підйом нових).")]
    [Min(0.1f)] public float layoutTransition = 2.5f;
    [Tooltip("На скільки острівці ховаються під воду.")]
    public float sinkDepth = 6f;
    [Tooltip("Сила трусіння камери під час заміни.")]
    [Range(0f, 1f)] public float layoutShake = 0.35f;

    [Header("Туман і небо")]
    public Color skyColor = new Color32(150, 205, 240, 255);
    [Tooltip("Початок туману, у розмірах арени.")]
    public float fogStart = 2.2f;
    [Tooltip("Кінець туману, у розмірах арени.")]
    public float fogEnd = 6.5f;

    Transform root;
    Transform[] layouts;
    int currentLayout;

    /// <summary>Який варіант розташування острівців зараз показано.</summary>
    public int CurrentLayout => currentLayout;

    void OnEnable()
    {
        if (levelLoader == null) levelLoader = FindAnyObjectByType<LevelLoader>();
        if (levelLoader == null) return;
        levelLoader.Loaded += Build;
        if (levelLoader.IsLoaded) Build();
    }

    void OnDisable()
    {
        if (levelLoader != null) levelLoader.Loaded -= Build;
    }

    public void Build()
    {
        StopAllCoroutines();
        if (root != null) Destroy(root.gameObject);
        root = new GameObject("Backdrop").transform;
        root.SetParent(transform, false);

        GridManager grid = levelLoader.grid;
        float cell = grid.cellSize;
        int w = grid.width, h = grid.height;
        float waterY = -cliffHeight;
        var rnd = new System.Random(seed);

        // ---- бортик і скелі навколо поля (по клітинці, щоб текстура не розтягувалась) ----
        for (int x = -ledgeWidth; x < w + ledgeWidth; x++)
        for (int y = -ledgeWidth; y < h + ledgeWidth; y++)
        {
            if (x >= 0 && y >= 0 && x < w && y < h) continue;
            Vector3 c = grid.GridToWorld(x, y);
            // невелика нерівність висоти зовнішнього краю — природніше
            bool outer = x == -ledgeWidth || y == -ledgeWidth || x == w + ledgeWidth - 1 || y == h + ledgeWidth - 1;
            float drop = outer ? (float)rnd.NextDouble() * 0.25f : 0f;
            Box("Cliff", cliffMaterial, c + Vector3.up * (waterY - drop) * 0.5f - Vector3.up * 0.05f,
                new Vector3(cell, cliffHeight - drop, cell));
            Box("Grass", grassMaterial, c + Vector3.down * (0.06f + drop), new Vector3(cell, 0.12f, cell));
        }
        // суцільна основа під полем — щоб у щілинах ніколи не було видно воду
        Vector3 center = grid.Center;
        Box("Base", cliffMaterial, center + Vector3.up * (waterY * 0.5f - 0.1f), new Vector3(w * cell, cliffHeight - 0.2f, h * cell));

        // ---- море ----
        // Сітка з дрібних квадратів, а не один величезний полігон: афінне накладання текстур
        // (як на PS1) на гігантському полігоні розмазує текстуру в суцільний колір.
        var water = new GameObject("Sea");
        water.transform.SetParent(root, false);
        water.transform.position = new Vector3(center.x, waterY, center.z);
        water.AddComponent<MeshFilter>().sharedMesh = WaterMesh(waterSize, waterTileSize);
        water.AddComponent<MeshRenderer>().sharedMaterial = waterMaterial;

        // ---- острівці: кілька варіантів розташування ----
        float arena = Mathf.Max(w, h) * cell;
        layouts = new Transform[Mathf.Max(1, layoutCount)];
        for (int l = 0; l < layouts.Length; l++)
        {
            layouts[l] = new GameObject($"Islets_{l + 1}").transform;
            layouts[l].SetParent(root, false);
            BuildIslets(layouts[l], new System.Random(seed + l * 101), center, arena, cell, waterY);
            SetLayoutDepth(l, l == 0 ? 0f : 1f);
        }
        currentLayout = 0;
        if (layouts.Length > 1 && Application.isPlaying) StartCoroutine(CycleLayouts());

        // ---- туман і фон ----
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = skyColor;
        RenderSettings.fogStartDistance = arena * fogStart;
        RenderSettings.fogEndDistance = arena * fogEnd;
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera != null)
        {
            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            targetCamera.backgroundColor = skyColor;
            targetCamera.farClipPlane = Mathf.Max(targetCamera.farClipPlane, arena * fogEnd + 20f);
        }
    }

    void BuildIslets(Transform parent, System.Random rnd, Vector3 center, float arena, float cell, float waterY)
    {
        for (int i = 0; i < islets; i++)
        {
            float angle = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float dist = arena * 0.5f + ledgeWidth * cell + 7f + (float)rnd.NextDouble() * arena * 1.6f;
            Vector3 pos = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * dist;
            float sx = 2f + (float)rnd.NextDouble() * 5f, sz = 2f + (float)rnd.NextDouble() * 5f;
            float height = 0.3f + (float)rnd.NextDouble() * 1.1f;
            float yaw = (float)rnd.NextDouble() * 90f;

            Transform islet = new GameObject("Islet").transform;
            islet.SetParent(parent, false);
            islet.SetPositionAndRotation(new Vector3(pos.x, waterY, pos.z), Quaternion.Euler(0f, yaw, 0f));
            Box("Rock", cliffMaterial, islet, new Vector3(0f, height * 0.5f - 0.6f, 0f), new Vector3(sx, height + 1.2f, sz));
            Box("Top", grassMaterial, islet, new Vector3(0f, height - 0.02f, 0f), new Vector3(sx * 0.96f, 0.12f, sz * 0.96f));

            int trees = rnd.NextDouble() < 0.6 ? 1 + rnd.Next(3) : 0;
            for (int t = 0; t < trees; t++)
            {
                var off = new Vector3(((float)rnd.NextDouble() - 0.5f) * sx * 0.6f, height, ((float)rnd.NextDouble() - 0.5f) * sz * 0.6f);
                float s = 0.7f + (float)rnd.NextDouble() * 0.6f;
                Box("Trunk", trunkMaterial, islet, off + Vector3.up * 0.6f * s, new Vector3(0.25f, 1.2f, 0.25f) * s);
                Box("Leaves", leavesMaterial, islet, off + Vector3.up * 1.45f * s, new Vector3(1.1f, 0.8f, 1.1f) * s, 45f);
                Box("LeavesTop", leavesMaterial, islet, off + Vector3.up * 2.0f * s, new Vector3(0.7f, 0.5f, 0.7f) * s, 20f);
            }
        }
    }

    /// <summary>Глибина варіанта: 0 — на місці, 1 — повністю під водою (і вимкнений).</summary>
    void SetLayoutDepth(int index, float depth01)
    {
        Transform layout = layouts[index];
        layout.localPosition = Vector3.down * (sinkDepth * depth01);
        bool visible = depth01 < 0.999f;
        if (layout.gameObject.activeSelf != visible) layout.gameObject.SetActive(visible);
    }

    /// <summary>Кожні 30–40 с старі острівці занурюються, нові піднімаються, камера трясеться.</summary>
    IEnumerator CycleLayouts()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(layoutInterval.x, layoutInterval.y));
            yield return SwitchLayout((currentLayout + 1) % layouts.Length);
        }
    }

    /// <summary>Перейти до іншого варіанта острівців (з анімацією).</summary>
    public IEnumerator SwitchLayout(int next)
    {
        int previous = currentLayout;
        if (next == previous) yield break;
        CameraShake.Add(layoutShake);
        bool rumbled = false;
        for (float t = 0f; t < layoutTransition; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / layoutTransition);
            SetLayoutDepth(previous, k);
            SetLayoutDepth(next, 1f - k);
            if (!rumbled && t > layoutTransition * 0.5f)
            {
                CameraShake.Add(layoutShake * 0.6f);
                rumbled = true;
            }
            yield return null;
        }
        SetLayoutDepth(previous, 1f);
        SetLayoutDepth(next, 0f);
        currentLayout = next;
    }

    /// <summary>Плоска сітка size×size з квадратами по tile одиниць; UV — у «повторах» текстури.</summary>
    static Mesh WaterMesh(float size, float tile)
    {
        int n = Mathf.Clamp(Mathf.CeilToInt(size / tile), 1, 250);
        float step = size / n, half = size * 0.5f;
        var vertices = new Vector3[(n + 1) * (n + 1)];
        var uvs = new Vector2[vertices.Length];
        var normals = new Vector3[vertices.Length];
        for (int z = 0; z <= n; z++)
        for (int x = 0; x <= n; x++)
        {
            int i = z * (n + 1) + x;
            vertices[i] = new Vector3(x * step - half, 0f, z * step - half);
            uvs[i] = new Vector2(x * step / tile, z * step / tile);
            normals[i] = Vector3.up;
        }
        var triangles = new int[n * n * 6];
        for (int z = 0, t = 0; z < n; z++)
        for (int x = 0; x < n; x++, t += 6)
        {
            int i = z * (n + 1) + x;
            triangles[t] = i; triangles[t + 1] = i + n + 1; triangles[t + 2] = i + 1;
            triangles[t + 3] = i + 1; triangles[t + 4] = i + n + 1; triangles[t + 5] = i + n + 2;
        }
        var mesh = new Mesh { name = "SeaGrid", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    GameObject Box(string name, Material material, Vector3 position, Vector3 scale) =>
        Box(name, material, root, position, scale, 0f, worldSpace: true);

    GameObject Box(string name, Material material, Transform parent, Vector3 localPosition, Vector3 scale, float yaw = 0f) =>
        Box(name, material, parent, localPosition, scale, yaw, worldSpace: false);

    GameObject Box(string name, Material material, Transform parent, Vector3 position, Vector3 scale, float yaw, bool worldSpace)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if (worldSpace) go.transform.position = position;
        else go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = blockMesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }
}
