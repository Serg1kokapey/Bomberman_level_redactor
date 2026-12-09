using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ворог-переслідувач: іде до гравця найкоротшим шляхом, знайденим A* з манхеттенською
/// евристикою (AStarPathfinder).
///
/// Шлях НЕ рахується щокадру. Перерахунок відбувається лише в центрі клітинки
/// (коли ворог вирішує наступний крок) і лише якщо:
///   - змінилось поле (GridManager.Version: зруйнований блок, нова бомба, вибух);
///   - гравець перейшов в іншу клітинку;
///   - минув repathInterval секунд (страховка).
/// Інакше ворог просто йде наступним кроком уже знайденого шляху.
/// Якщо до гравця не дістатися (закритий блоками чи бомбами) — блукає, як базовий ворог.
///
/// Радіус агресії (aggroRange > 0): ворог блукає, доки гравець не підійде ближче за aggroRange клітинок,
/// і переслідує, доки той не відійде далі за giveUpRange (так працює шипата черепаха).
/// aggroRange = 0 — переслідує завжди (квітка).
/// </summary>
public class EnemyChaser : EnemyMovement
{
    [Tooltip("Не рідше ніж раз на стільки секунд шлях перераховується, навіть якщо нічого не змінилось.")]
    [Min(0.1f)] public float repathInterval = 1f;

    [Header("Агресія")]
    [Tooltip("0 — переслідує завжди. Інакше починає переслідувати, коли гравець ближче за стільки клітинок (по сітці).")]
    [Min(0)] public int aggroRange = 0;
    [Tooltip("Кидає переслідування, коли гравець далі за стільки клітинок.")]
    [Min(0)] public int giveUpRange = 6;

    /// <summary>Ворог зараз женеться за гравцем.</summary>
    public bool IsChasing { get; private set; }

    /// <summary>Почав / перестав переслідувати (для анімації).</summary>
    public event System.Action<bool> ChasingChanged;

    [Tooltip("Малювати поточний шлях у вікні Scene (для налагодження).")]
    public bool drawPath = true;

    readonly AStarPathfinder pathfinder = new AStarPathfinder();
    readonly List<Vector2Int> path = new List<Vector2Int>();
    int pathStep;

    int lastGridVersion = -1;
    Vector2Int lastPlayerCell = new Vector2Int(int.MinValue, int.MinValue);
    float lastRepathTime = float.NegativeInfinity;

    /// <summary>Скільки разів шлях перераховувався (для налагодження / звіту).</summary>
    public int RepathCount { get; private set; }

    /// <summary>Чи є зараз шлях до гравця.</summary>
    public bool HasPath => path.Count > 0 && pathStep < path.Count;

    protected override Vector2Int ChooseDirection(Vector2Int cell)
    {
        PlayerHealth player = GameManager.Instance != null ? GameManager.Instance.Player : null;
        if (player == null || player.IsDead) { SetChasing(false); return WanderDirection(cell); }

        Vector2Int playerCell = Grid.WorldToGrid(player.Position);
        if (aggroRange > 0)
        {
            int distance = AStarPathfinder.Manhattan(cell, playerCell);
            if (!IsChasing && distance <= aggroRange) SetChasing(true);
            else if (IsChasing && distance > giveUpRange) SetChasing(false);
            if (!IsChasing) return WanderDirection(cell);
        }
        else SetChasing(true);
        if (NeedsRepath(playerCell)) Repath(cell, playerCell);

        // наступний крок шляху: має бути сусідньою клітинкою і досі прохідною
        if (HasPath)
        {
            Vector2Int next = path[pathStep];
            Vector2Int dir = next - cell;
            if (AStarPathfinder.Manhattan(cell, next) == 1 && Grid.IsWalkable(next))
            {
                pathStep++;
                return dir;
            }
            Repath(cell, playerCell); // шлях зіпсувався — рахуємо заново
            if (HasPath)
            {
                Vector2Int retry = path[pathStep++];
                return retry - cell;
            }
        }

        return cell == playerCell ? Vector2Int.zero : WanderDirection(cell);
    }

    void SetChasing(bool chasing)
    {
        if (chasing == IsChasing) return;
        IsChasing = chasing;
        if (!chasing) path.Clear();
        ChasingChanged?.Invoke(chasing);
    }

    bool NeedsRepath(Vector2Int playerCell) =>
        Grid.Version != lastGridVersion ||
        playerCell != lastPlayerCell ||
        Time.time - lastRepathTime >= repathInterval ||
        !HasPath;

    void Repath(Vector2Int from, Vector2Int playerCell)
    {
        lastGridVersion = Grid.Version;
        lastPlayerCell = playerCell;
        lastRepathTime = Time.time;
        RepathCount++;

        pathStep = 0;
        if (!pathfinder.FindPath(Grid.width, Grid.height, from, playerCell, c => Grid.IsWalkable(c), path))
            path.Clear();
    }

    void OnDrawGizmos()
    {
        if (!drawPath || Grid == null || !HasPath) return;
        Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.9f);
        Vector3 prev = transform.position + Vector3.up * 0.15f;
        for (int i = pathStep; i < path.Count; i++)
        {
            Vector3 p = Grid.GridToWorld(path[i]) + Vector3.up * 0.15f;
            Gizmos.DrawLine(prev, p);
            Gizmos.DrawWireCube(p, Vector3.one * 0.2f);
            prev = p;
        }
    }
}
