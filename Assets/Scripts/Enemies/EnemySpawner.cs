using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Створює ворогів на точках 'Enemy' з JSON рівня, щойно LevelLoader побудував рівень.
/// Префаб обирається за типом ворога (поле "enemy" у legend: wander, chaser).
/// Вороги з'являються дочірніми об'єктами спавнера.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Serializable]
    public class EnemyPrefab
    {
        [Tooltip("Тип з EnemyTypes: wander або chaser.")]
        public string type = EnemyTypes.Wander;
        public GameObject prefab;
    }

    public LevelLoader levelLoader;

    [Tooltip("Префаби для кожного типу ворога. Кілька префабів одного типу — варіанти моба, обирається випадковий. Невідомий тип — береться перший.")]
    public EnemyPrefab[] enemyPrefabs;

    readonly List<GameObject> enemies = new List<GameObject>();

    /// <summary>Скільки ворогів ще живі.</summary>
    public int AliveCount
    {
        get
        {
            enemies.RemoveAll(e => e == null);
            int alive = 0;
            foreach (var e in enemies)
                if (!e.TryGetComponent(out EnemyHealth h) || !h.IsDead) alive++;
            return alive;
        }
    }

    void OnEnable()
    {
        if (levelLoader == null) levelLoader = FindAnyObjectByType<LevelLoader>();
        if (levelLoader == null) return;

        levelLoader.Loaded += Spawn;
        if (levelLoader.IsLoaded) Spawn();
    }

    void OnDisable()
    {
        if (levelLoader != null) levelLoader.Loaded -= Spawn;
    }

    readonly List<GameObject> variants = new List<GameObject>();

    /// <summary>
    /// Префаб для типу ворога. Якщо для одного типу задано кілька префабів —
    /// це варіанти одного моба (однаковий алгоритм, різні моделі): береться випадковий.
    /// </summary>
    GameObject PrefabFor(string type)
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0) return null;
        variants.Clear();
        foreach (var e in enemyPrefabs)
            if (e.prefab != null && EnemyTypes.Normalize(e.type) == type) variants.Add(e.prefab);
        if (variants.Count > 0) return variants[UnityEngine.Random.Range(0, variants.Count)];
        return enemyPrefabs[0].prefab;
    }

    void Spawn()
    {
        foreach (var e in enemies)
            if (e != null) Destroy(e);
        enemies.Clear();

        for (int i = 0; i < levelLoader.EnemySpawns.Count; i++)
        {
            LevelLoader.EnemySpawn spawn = levelLoader.EnemySpawns[i];
            GameObject prefab = PrefabFor(spawn.type);
            if (prefab == null)
            {
                Debug.LogError($"EnemySpawner: немає префаба для ворога типу \"{spawn.type}\".", this);
                continue;
            }

            GameObject enemy = Instantiate(prefab, levelLoader.grid.GridToWorld(spawn.cell), Quaternion.identity, transform);
            enemy.name = $"Enemy_{i + 1}_{spawn.type}";
            enemies.Add(enemy);
        }
    }
}
