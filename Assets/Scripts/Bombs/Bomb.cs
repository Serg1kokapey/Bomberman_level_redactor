using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Бомба в клітинці сітки: відлічує таймер і вибухає.
///
/// Вибух:
/// 1) зона рахується BFS-ом (ExplosionCalculator);
/// 2) з'являється вогонь (Explosion), який зачіпає гравця й ворогів;
/// 3) інші бомби в зоні детонують ланцюгом;
/// 4) зламні блоки в зоні руйнуються, а клітинка бомби звільняється.
///
/// Ставить бомбу PlayerBombPlacer через GridManager.Place (тип клітинки Bomb — крізь неї не пройти).
/// </summary>
public class Bomb : MonoBehaviour
{
    public Explosion explosionPrefab;

    [Tooltip("Модель, яка пульсує, поки горить ґніт.")]
    public Transform model;

    [Tooltip("true — класичний хрест; false — вогонь огинає кути.")]
    public bool straightLines = true;

    [Header("Пульсація")]
    public float pulseAmount = 0.12f;
    public float pulseSpeedStart = 6f;
    public float pulseSpeedEnd = 22f;

    /// <summary>Будь-яка бомба поставлена (для ефектів).</summary>
    public static event System.Action<Bomb> Placed;

    /// <summary>Будь-яка бомба вибухнула: центр і кількість клітинок вогню (для ефектів).</summary>
    public static event System.Action<Vector3, int> Exploded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Placed = null; Exploded = null; }

    [Tooltip("Лампочка дистанційної бомби — блимає, поки бомба чекає на детонатор.")]
    public Renderer beacon;

    [Tooltip("Бомба «вистрибує» при появі (сплющення-розтягування).")]
    public bool spawnPop = true;

    GridManager grid;
    float age;
    int range;
    float fuseTime;
    Vector3 modelBaseScale;
    bool exploded;

    public Vector2Int Cell { get; private set; }

    /// <summary>Скільки секунд лишилось до вибуху.</summary>
    public float TimeLeft { get; private set; }

    /// <summary>Дистанційна бомба: сама не вибухає, лише від детонатора або від іншого вибуху.</summary>
    public bool IsRemote { get; private set; }

    /// <summary>Запустити таймер. Викликається одразу після створення бомби.</summary>
    public void Arm(GridManager grid, Vector2Int cell, int range, float fuseTime)
    {
        this.grid = grid;
        this.range = range;
        this.fuseTime = fuseTime;
        Cell = cell;
        TimeLeft = fuseTime;

        if (model == null) model = transform;
        modelBaseScale = model.localScale;
        Placed?.Invoke(this);
    }

    /// <summary>Поставити дистанційну бомбу (без таймера).</summary>
    public void ArmRemote(GridManager grid, Vector2Int cell, int range)
    {
        Arm(grid, cell, range, 1f);
        IsRemote = true;
    }

    /// <summary>Детонатор пропав — бомба знову рахує таймер.</summary>
    public void MakeTimed(float fuse)
    {
        IsRemote = false;
        fuseTime = fuse;
        TimeLeft = fuse;
        if (beacon != null) beacon.enabled = false;
    }

    void Update()
    {
        if (grid == null || exploded) return;

        age += Time.deltaTime;
        if (IsRemote)
        {
            // чекає на детонатор: повільно «дихає», лампочка блимає
            if (beacon != null) beacon.enabled = Mathf.Repeat(Time.time * 2.5f, 1f) < 0.5f;
            Pulse();
            return;
        }
        TimeLeft -= Time.deltaTime;
        Pulse();

        if (TimeLeft <= 0f) Explode();
    }

    void Pulse()
    {
        float progress = IsRemote ? 0f : 1f - Mathf.Clamp01(TimeLeft / fuseTime);    // 0 → 1 до вибуху
        float speed = Mathf.Lerp(pulseSpeedStart, pulseSpeedEnd, progress);
        float k = 1f + Mathf.Sin(Time.time * speed) * pulseAmount;
        Vector3 scale = modelBaseScale * k;

        // поява: сплющена → витягнута → норма (за 0.25 с)
        if (spawnPop && age < 0.25f)
        {
            float t = age / 0.25f;
            float squash = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * 0.35f;
            scale = Vector3.Scale(scale, new Vector3(1f + squash, 1f - squash, 1f + squash));
        }
        model.localScale = scale;
    }

    /// <summary>Підірвати бомбу зараз (по таймеру або ланцюгом від іншої бомби).</summary>
    public void Explode()
    {
        if (exploded || grid == null) return;
        exploded = true;

        List<ExplosionCalculator.BlastCell> blast = ExplosionCalculator.Calculate(grid, Cell, range, straightLines);

        if (explosionPrefab != null)
        {
            Explosion explosion = Instantiate(explosionPrefab, grid.transform);
            explosion.Init(grid, blast);
        }
        Exploded?.Invoke(grid.GridToWorld(Cell), blast.Count);
        AudioManager.Play(Sfx.Explosion, 1f, 0.08f);
        CameraShake.Add(0.45f);

        // Спершу ланцюг: сусідні бомби рахують свою зону, поки блоки ще цілі.
        foreach (var b in blast)
        {
            if (b.cell == Cell || grid.GetCell(b.cell) != CellType.Bomb) continue;
            GameObject other = grid.GetOccupant(b.cell.x, b.cell.y);
            if (other != null && other.TryGetComponent(out Bomb otherBomb)) otherBomb.Explode();
        }

        // Потім ламаємо блоки.
        foreach (var b in blast)
            grid.DestroyBlock(b.cell.x, b.cell.y);

        // І звільняємо свою клітинку (знищує і цей об'єкт).
        grid.Clear(Cell.x, Cell.y);
    }
}
