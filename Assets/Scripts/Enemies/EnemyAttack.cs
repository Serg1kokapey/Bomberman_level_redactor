using UnityEngine;

/// <summary>
/// Ворог убиває гравця дотиком: якщо вони ближче за touchDistance клітинки — гравець гине.
/// </summary>
public class EnemyAttack : MonoBehaviour
{
    [Tooltip("Відстань дотику в клітинках (між центрами ворога і гравця).")]
    [Range(0.1f, 1f)] public float touchDistance = 0.6f;

    void Update()
    {
        GameManager game = GameManager.Instance;
        if (game == null || game.CurrentState != GameManager.State.Playing) return;

        PlayerHealth player = game.Player;
        if (player == null || player.IsDead) return;

        GridManager grid = GridManager.Instance;
        float cell = grid != null ? grid.cellSize : 1f;

        Vector3 delta = player.Position - transform.position;
        delta.y = 0f;
        if (delta.sqrMagnitude <= (touchDistance * cell) * (touchDistance * cell))
        {
            if (TryGetComponent(out EnemyAnimator anim)) anim.PlayAttack();
            player.Die();
        }
    }
}
