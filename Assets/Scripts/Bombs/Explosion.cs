using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Вогонь одного вибуху: по язику полум'я на кожну клітинку зони.
/// Поки вогонь живий, кожен IBlastReceiver у цих клітинках отримує OnBlast
/// (тож забігти у вогонь теж смертельно).
/// Полум'я з'являється хвилею — крок BFS за кроком — і згасає.
/// </summary>
public class Explosion : MonoBehaviour
{
    [Tooltip("Префаб язика полум'я на одну клітинку.")]
    public GameObject flamePrefab;

    [Tooltip("Скільки секунд горить вогонь.")]
    [Min(0.05f)] public float duration = 0.6f;

    [Tooltip("Затримка появи полум'я на кожен крок BFS (суто візуально).")]
    [Min(0f)] public float stepDelay = 0.03f;

    [Tooltip("Висота центру полум'я над підлогою, у клітинках.")]
    public float heightOffset = 0.5f;

    struct Flame
    {
        public Transform transform;
        public Vector3 baseScale;
        public float appearAt;
    }

    readonly List<Flame> flames = new List<Flame>();
    readonly HashSet<Vector2Int> cells = new HashSet<Vector2Int>();
    GridManager grid;
    float age;
    float lifetime;

    public void Init(GridManager grid, List<ExplosionCalculator.BlastCell> blast)
    {
        this.grid = grid;
        int maxDistance = 0;

        foreach (var b in blast)
        {
            cells.Add(b.cell);
            maxDistance = Mathf.Max(maxDistance, b.distance);
            if (flamePrefab == null) continue;

            Vector3 pos = grid.GridToWorld(b.cell) + Vector3.up * (heightOffset * grid.cellSize);
            GameObject go = Instantiate(flamePrefab, pos, Quaternion.identity, transform);
            go.name = $"Flame_{b.cell.x}_{b.cell.y}";
            go.SetActive(false);
            flames.Add(new Flame
            {
                transform = go.transform,
                baseScale = go.transform.localScale,
                appearAt = b.distance * stepDelay
            });
        }

        lifetime = duration + maxDistance * stepDelay;
    }

    void Update()
    {
        if (grid == null) return;
        age += Time.deltaTime;

        UpdateFlames();
        HitReceivers();

        if (age >= lifetime) Destroy(gameObject);
    }

    void UpdateFlames()
    {
        foreach (var f in flames)
        {
            float t = (age - f.appearAt) / duration;   // 0 → 1 за життя цього язика
            bool visible = t >= 0f && t < 1f;
            if (f.transform.gameObject.activeSelf != visible) f.transform.gameObject.SetActive(visible);
            if (!visible) continue;

            // швидко спалахує і плавно згасає
            float size = t < 0.15f ? Mathf.Lerp(0.4f, 1f, t / 0.15f) : Mathf.Lerp(1f, 0.2f, (t - 0.15f) / 0.85f);
            f.transform.localScale = f.baseScale * size;
        }
    }

    void HitReceivers()
    {
        foreach (IBlastReceiver r in BlastReceivers.Snapshot())
            if (cells.Contains(grid.WorldToGrid(r.Position)))
                r.OnBlast();
    }
}
