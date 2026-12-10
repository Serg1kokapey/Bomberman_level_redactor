using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Перевірка рівня перед збереженням: чи можна його пройти.
///
/// Для кожної точки спавну запускається пошук у ширину (BFS) по прохідних клітинках
/// і перевіряється, чи досяжний вихід. Прохідні — усе, крім незламних стін:
/// зламні блоки (і блок над дверима) вважаються прохідними, бо їх можна підірвати.
/// Край поля — непрохідний.
///
/// Вихід можна не ставити: тоді гра сховає його під випадковим зламним блоком, досяжним від старту.
/// У такому разі перевіряється, що з кожної точки спавну можна дійти хоча б до одного зламного блока.
///
/// Також кожен ворог має бути досяжний з кожної точки спавну: вихід відчиняється, лише коли всі вороги знищені,
/// тож ворог, замурований незламними стінами, робить рівень непрохідним.
/// </summary>
public static class LevelValidator
{
    public class Result
    {
        public readonly List<string> Errors = new List<string>();
        public readonly List<Vector2Int> BadSpawns = new List<Vector2Int>();
        public bool IsValid => Errors.Count == 0;
        public string Message => string.Join("\n", Errors);
    }

    static readonly Vector2Int[] Directions =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };

    public static Result Validate(EditorLevel level)
    {
        var result = new Result();
        List<Vector2Int> spawns = level.FindAll(EditorCellKind.Spawn);
        List<Vector2Int> exits = level.FindAll(EditorCellKind.Exit);
        List<Vector2Int> breakables = level.FindAll(EditorCellKind.Breakable);
        List<Vector2Int> enemies = level.FindAll(EditorCellKind.Enemy);

        if (spawns.Count == 0) result.Errors.Add("There is no player spawn point.");
        if (exits.Count == 0 && breakables.Count == 0)
            result.Errors.Add("There is no exit. Place an exit, or at least one breakable block (the exit will then be hidden under a random block).");
        if (exits.Count > 1) result.Errors.Add($"There are {exits.Count} exits — only one is allowed.");
        if (!result.IsValid) return result;

        foreach (Vector2Int spawn in spawns)
        {
            // усе, куди можна дійти від цієї точки старту (зламні блоки можна підірвати — вони прохідні)
            bool[,] reach = ReachableFrom(level, spawn);
            bool bad = false;

            bool exitOk = exits.Count == 1 ? reach[exits[0].x, exits[0].y] : breakables.Exists(b => reach[b.x, b.y]);
            if (!exitOk)
            {
                bad = true;
                result.Errors.Add(exits.Count == 1
                    ? $"The exit can't be reached from spawn ({spawn.x}, {spawn.y})."
                    : $"From spawn ({spawn.x}, {spawn.y}) no breakable block can be reached to hide the exit under.");
            }

            // щоб вихід відчинився, треба знищити всіх ворогів — до кожного має бути шлях
            foreach (Vector2Int enemy in enemies)
            {
                if (reach[enemy.x, enemy.y]) continue;
                bad = true;
                result.Errors.Add($"The enemy at ({enemy.x}, {enemy.y}) is walled off from spawn ({spawn.x}, {spawn.y}) — it can't be destroyed, so the exit never opens.");
            }
            if (bad) result.BadSpawns.Add(spawn);
        }
        return result;
    }

    /// <summary>BFS від start: які клітинки досяжні (стіни й край поля непрохідні, зламні блоки — прохідні).</summary>
    public static bool[,] ReachableFrom(EditorLevel level, Vector2Int start)
    {
        var visited = new bool[level.Width, level.Height];
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        visited[start.x, start.y] = true;
        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            foreach (Vector2Int dir in Directions)
            {
                Vector2Int next = cell + dir;
                if (!level.InBounds(next) || visited[next.x, next.y]) continue;
                if (!level.Get(next).IsPassableForValidation) continue;
                visited[next.x, next.y] = true;
                queue.Enqueue(next);
            }
        }
        return visited;
    }

    /// <summary>BFS від start: чи можна дійти до goal по прохідних клітинках.</summary>
    public static bool IsReachable(EditorLevel level, Vector2Int start, Vector2Int goal)
    {
        var visited = new bool[level.Width, level.Height];
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        visited[start.x, start.y] = true;

        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            if (cell == goal) return true;

            foreach (Vector2Int dir in Directions)
            {
                Vector2Int next = cell + dir;
                if (!level.InBounds(next) || visited[next.x, next.y]) continue;
                if (!level.Get(next).IsPassableForValidation) continue;
                visited[next.x, next.y] = true;
                queue.Enqueue(next);
            }
        }
        return false;
    }
}
