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

        if (spawns.Count == 0) result.Errors.Add("На рівні немає точки спавну гравця.");
        if (exits.Count == 0 && breakables.Count == 0)
            result.Errors.Add("На рівні немає виходу. Постав вихід або хоча б один зламний блок — тоді вихід сховається під випадковим блоком.");
        if (exits.Count > 1) result.Errors.Add($"На рівні {exits.Count} виходи — має бути один.");
        if (!result.IsValid) return result;

        foreach (Vector2Int spawn in spawns)
        {
            bool ok = exits.Count == 1 ? IsReachable(level, spawn, exits[0]) : breakables.Exists(b => IsReachable(level, spawn, b));
            if (ok) continue;
            result.BadSpawns.Add(spawn);
            result.Errors.Add(exits.Count == 1
                ? $"Вихід недосяжний з точки спавну ({spawn.x}, {spawn.y})."
                : $"З точки спавну ({spawn.x}, {spawn.y}) не дійти до жодного зламного блока, під яким міг би бути вихід.");
        }
        return result;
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
