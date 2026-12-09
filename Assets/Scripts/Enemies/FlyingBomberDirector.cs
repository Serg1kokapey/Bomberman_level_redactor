using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Час від часу випускає літаючого бомбардувальника (FlyingBomber): він пролітає над ареною
/// і скидає бомбу на вільну клітинку неподалік від гравця. Одночасно — не більше одного.
/// Працює, лише поки йде партія (не на паузі, не після кінця гри).
/// </summary>
public class FlyingBomberDirector : MonoBehaviour
{
    public LevelLoader levelLoader;
    public FlyingBomber bomberPrefab;

    [Tooltip("Через скільки секунд після старту прилітає вперше (від–до).")]
    public Vector2 firstDelay = new Vector2(15f, 20f);
    [Tooltip("Інтервал між прильотами (від–до), секунд.")]
    public Vector2 interval = new Vector2(25f, 40f);

    [Tooltip("На якій відстані від гравця (у клітинках, манхеттенська) обирати ціль.")]
    public Vector2Int targetDistance = new Vector2Int(1, 4);

    [Tooltip("Наскільки далеко за краєм арени він з'являється і зникає.")]
    public float offscreenMargin = 10f;

    float timer;
    FlyingBomber active;
    bool armed;

    void OnEnable()
    {
        if (levelLoader == null) levelLoader = FindAnyObjectByType<LevelLoader>();
        if (levelLoader == null) return;
        levelLoader.Loaded += OnLevelLoaded;
        if (levelLoader.IsLoaded) OnLevelLoaded();
    }

    void OnDisable()
    {
        if (levelLoader != null) levelLoader.Loaded -= OnLevelLoaded;
    }

    void OnLevelLoaded()
    {
        timer = Random.Range(firstDelay.x, firstDelay.y);
        armed = levelLoader.FlyingBomber;   // автор рівня міг вимкнути бомбардувальника в редакторі
    }

    void Update()
    {
        if (!armed || bomberPrefab == null) return;
        GameManager game = GameManager.Instance;
        if (game == null || game.CurrentState != GameManager.State.Playing) return;
        if (active != null) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(interval.x, interval.y);
        Launch();
    }

    /// <summary>Випустити бомбардувальника зараз (повертає false, якщо нема куди скинути бомбу).</summary>
    public bool Launch()
    {
        GridManager grid = levelLoader.grid;
        PlayerHealth player = GameManager.Instance != null ? GameManager.Instance.Player : null;
        if (grid == null || !grid.IsBuilt || player == null || player.IsDead) return false;

        Vector2Int playerCell = grid.WorldToGrid(player.Position);
        if (!PickTarget(grid, playerCell, out Vector2Int target)) return false;

        // летить по прямій через ціль: вздовж рядка або стовпця, з випадкового боку
        bool horizontal = Random.value < 0.5f;
        float sign = Random.value < 0.5f ? -1f : 1f;
        Vector3 dir = horizontal ? new Vector3(sign, 0f, 0f) : new Vector3(0f, 0f, sign);
        float reach = Mathf.Max(grid.width, grid.height) * grid.cellSize * 0.5f + offscreenMargin;
        Vector3 above = grid.GridToWorld(target) + Vector3.up * bomberPrefab.flyHeight;
        Vector3 center = grid.Center + Vector3.up * bomberPrefab.flyHeight;
        Vector3 from = new Vector3(horizontal ? center.x - dir.x * reach : above.x, above.y, horizontal ? above.z : center.z - dir.z * reach);
        Vector3 to = new Vector3(horizontal ? center.x + dir.x * reach : above.x, above.y, horizontal ? above.z : center.z + dir.z * reach);

        active = Instantiate(bomberPrefab, from, Quaternion.identity, transform);
        active.name = "FlyingBomber";
        active.Launch(grid, target, from, to);
        return true;
    }

    bool PickTarget(GridManager grid, Vector2Int playerCell, out Vector2Int target)
    {
        var near = new List<Vector2Int>();
        var any = new List<Vector2Int>();
        for (int x = 0; x < grid.width; x++)
        for (int y = 0; y < grid.height; y++)
        {
            var c = new Vector2Int(x, y);
            if (grid.GetCell(c) != CellType.Empty || c == playerCell) continue;
            any.Add(c);
            int d = AStarPathfinder.Manhattan(c, playerCell);
            if (d >= targetDistance.x && d <= targetDistance.y) near.Add(c);
        }

        List<Vector2Int> pool = near.Count > 0 ? near : any;
        target = pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : default;
        return pool.Count > 0;
    }
}
