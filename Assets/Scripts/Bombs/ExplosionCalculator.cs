using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Розрахунок зони вибуху пошуком у ширину (BFS) по сітці.
///
/// Старт — клітинка бомби (відстань 0). З черги беремо клітинку і додаємо сусідів з відстанню +1,
/// доки не досягнемо радіуса. Правила поширення:
/// - Wall (незламна стіна)     — у зону не входить і вогонь не пропускає;
/// - Breakable (зламний блок)  — входить у зону (буде зламаний), але далі вогонь не йде;
/// - Bomb (інша бомба)         — входить у зону (здетонує ланцюгом), далі вогонь не йде;
/// - Empty                     — входить і пропускає далі.
///
/// straightLines = true  — класичний «хрест»: від бомби 4 промені, кожна клітинка продовжує
///                         лише в напрямку, яким до неї прийшли.
/// straightLines = false — повний BFS: вогонь огинає кути (ромб у межах радіуса).
/// </summary>
public static class ExplosionCalculator
{
    /// <summary>Клітинка вибуху і її відстань від бомби (крок BFS).</summary>
    public struct BlastCell
    {
        public Vector2Int cell;
        public int distance;

        public BlastCell(Vector2Int cell, int distance)
        {
            this.cell = cell;
            this.distance = distance;
        }
    }

    static readonly Vector2Int[] Directions =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };

    /// <summary>
    /// Усі клітинки, яких дістане вибух, у порядку BFS (спершу ближчі).
    /// Сітку не змінює — лише рахує.
    /// </summary>
    public static List<BlastCell> Calculate(GridManager grid, Vector2Int origin, int range, bool straightLines = true)
    {
        var result = new List<BlastCell>();
        var visited = new HashSet<Vector2Int> { origin };
        // у вузлі черги зберігаємо ще й напрямок, яким прийшли (для режиму «хрест»)
        var queue = new Queue<(Vector2Int cell, Vector2Int dir, int distance)>();
        queue.Enqueue((origin, Vector2Int.zero, 0));

        while (queue.Count > 0)
        {
            var (cell, cameFrom, distance) = queue.Dequeue();
            result.Add(new BlastCell(cell, distance));

            // блок чи інша бомба «поглинають» вогонь — далі від них не поширюємось
            if (cell != origin && grid.GetCell(cell) != CellType.Empty) continue;
            if (distance >= range) continue;

            foreach (Vector2Int dir in Directions)
            {
                if (straightLines && cameFrom != Vector2Int.zero && dir != cameFrom) continue;

                Vector2Int next = cell + dir;
                if (visited.Contains(next)) continue;
                if (grid.GetCell(next) == CellType.Wall) continue; // стіна (і край мапи) зупиняє вогонь

                visited.Add(next);
                queue.Enqueue((next, dir, distance + 1));
            }
        }

        return result;
    }
}
