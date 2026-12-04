using System;
using UnityEngine;

/// <summary>
/// Кидає бонуси з розбитих коробок: коли GridManager повідомляє про зруйнований блок,
/// з шансом dropChance у тій клітинці з'являється випадковий бонус.
/// З блока, під яким двері, бонус не випадає.
/// </summary>
public class PowerUpSpawner : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        public PowerUp prefab;
        [Tooltip("Відносна вага: що більша, то частіше випадає.")]
        [Min(0f)] public float weight = 1f;
    }

    public LevelLoader levelLoader;

    [Tooltip("Шанс, що з коробки випаде бонус.")]
    [Range(0f, 1f)] public float dropChance = 0.35f;

    public Entry[] powerUps;

    GridManager grid;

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
        if (grid != null) grid.BlockDestroyed -= OnBlockDestroyed;
    }

    void OnLevelLoaded()
    {
        PowerUp.DestroyAll();

        if (grid != null) grid.BlockDestroyed -= OnBlockDestroyed;
        grid = levelLoader.grid;
        grid.BlockDestroyed += OnBlockDestroyed;
    }

    void OnBlockDestroyed(Vector2Int cell)
    {
        if (levelLoader.HasExit && cell == levelLoader.ExitCell) return;
        if (UnityEngine.Random.value > dropChance) return;

        PowerUp prefab = PickRandom();
        if (prefab != null) Spawn(prefab, cell);
    }

    /// <summary>Поставити конкретний бонус у клітинку.</summary>
    public PowerUp Spawn(PowerUp prefab, Vector2Int cell)
    {
        PowerUp p = Instantiate(prefab, grid.GridToWorld(cell), Quaternion.identity, transform);
        p.name = $"{prefab.name}_{cell.x}_{cell.y}";
        p.Init(cell);
        return p;
    }

    /// <summary>Префаб бонуса потрібного типу (зі списку powerUps, навіть із вагою 0).</summary>
    public PowerUp PrefabFor(PowerUpType type)
    {
        if (powerUps == null) return null;
        foreach (var e in powerUps)
            if (e.prefab != null && e.prefab.type == type) return e.prefab;
        return null;
    }

    /// <summary>
    /// Покласти бонус «десь неподалік» від клітинки from: на вільну клітинку за 2–3 кроки
    /// (шукає обходом у ширину по прохідних клітинках). false — якщо місця немає.
    /// </summary>
    public bool DropNear(PowerUpType type, Vector2Int from)
    {
        PowerUp prefab = PrefabFor(type);
        if (prefab == null || grid == null) return false;

        var dist = new System.Collections.Generic.Dictionary<Vector2Int, int> { [from] = 0 };
        var queue = new System.Collections.Generic.Queue<Vector2Int>();
        queue.Enqueue(from);
        var near = new System.Collections.Generic.List<Vector2Int>();
        var any = new System.Collections.Generic.List<Vector2Int>();
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (queue.Count > 0)
        {
            Vector2Int c = queue.Dequeue();
            int d = dist[c];
            if (d >= 1 && grid.GetCell(c) == CellType.Empty && !PowerUp.TryGetAt(c, out _))
            {
                if (d >= 2 && d <= 3) near.Add(c); else any.Add(c);
            }
            if (d >= 6) continue;
            foreach (Vector2Int dir in dirs)
            {
                Vector2Int n = c + dir;
                if (dist.ContainsKey(n) || !grid.IsWalkable(n)) continue;
                dist[n] = d + 1;
                queue.Enqueue(n);
            }
        }
        var pool = near.Count > 0 ? near : any;
        if (pool.Count == 0) return false;
        Spawn(prefab, pool[UnityEngine.Random.Range(0, pool.Count)]);
        return true;
    }

    PowerUp PickRandom()
    {
        if (powerUps == null || powerUps.Length == 0) return null;

        float total = 0f;
        foreach (var e in powerUps) if (e.prefab != null) total += e.weight;
        if (total <= 0f) return null;

        float roll = UnityEngine.Random.value * total;
        foreach (var e in powerUps)
        {
            if (e.prefab == null) continue;
            roll -= e.weight;
            if (roll <= 0f) return e.prefab;
        }
        return powerUps[powerUps.Length - 1].prefab;
    }
}
