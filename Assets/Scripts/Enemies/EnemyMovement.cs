using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Рух ворога від центру клітинки до центру сусідньої + «базовий» ворог із хаотичним блуканням.
///
/// Рішення, куди йти, ворог приймає лише в центрі клітинки (метод ChooseDirection) —
/// не щокадру. Тут воно випадкове:
/// - з шансом keepDirectionChance іде прямо, якщо там вільно;
/// - інакше обирає випадковий вільний напрямок, але не розвертається назад,
///   якщо є інший вибір (так він не тупцює на місці);
/// - у глухому куті розвертається.
/// Якщо клітинку, куди він іде, раптом зайняли (поставили бомбу) — повертається назад.
///
/// Інші типи ворогів (EnemyChaser) перевизначають ChooseDirection.
/// </summary>
public class EnemyMovement : MonoBehaviour
{
    [Tooltip("Швидкість у клітинках за секунду.")]
    [Min(0.1f)] public float speed = 2f;

    [Tooltip("Шанс продовжити рух прямо, коли є інші варіанти.")]
    [Range(0f, 1f)] public float keepDirectionChance = 0.6f;

    [Tooltip("Модель, яка повертається в бік руху. Порожньо — повертається весь об'єкт.")]
    public Transform model;

    [Min(0f)] public float turnSpeed = 720f;

    protected static readonly Vector2Int[] Directions =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };

    readonly List<Vector2Int> options = new List<Vector2Int>(4);
    Vector2Int fromCell;
    Vector2Int targetCell;
    bool hasTarget;

    protected GridManager Grid { get; private set; }

    /// <summary>Поточний напрямок руху.</summary>
    protected Vector2Int Direction { get; private set; }

    /// <summary>Клітинка, в якій зараз ворог.</summary>
    public Vector2Int Cell => Grid != null ? Grid.WorldToGrid(transform.position) : Vector2Int.zero;

    protected virtual void Awake()
    {
        if (model == null) model = transform;
    }

    protected virtual void Start()
    {
        Grid = GridManager.Instance;
        if (Grid == null)
        {
            Debug.LogError($"{GetType().Name}: на сцені немає GridManager.", this);
            enabled = false;
            return;
        }

        fromCell = Cell;
        transform.position = Grid.GridToWorld(fromCell);
    }

    protected virtual void Update()
    {
        if (Grid == null || !Grid.IsBuilt) return;

        if (!hasTarget && !PickNext(fromCell)) return; // нема куди йти — стоїмо

        // клітинку попереду зайняли — розвертаємось туди, звідки йшли
        if (!Grid.IsWalkable(targetCell))
        {
            if (!Grid.IsWalkable(fromCell)) return;
            (fromCell, targetCell) = (targetCell, fromCell);
            Direction = -Direction;
        }

        Vector3 target = Grid.GridToWorld(targetCell);
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Grid.cellSize * Time.deltaTime);

        if ((transform.position - target).sqrMagnitude < 0.000001f)
        {
            transform.position = target;
            fromCell = targetCell;
            hasTarget = false;
            OnCellReached(fromCell);
        }

        RotateModel();
    }

    bool PickNext(Vector2Int cell)
    {
        Vector2Int dir = ChooseDirection(cell);
        if (dir == Vector2Int.zero) return false;

        Direction = dir;
        targetCell = cell + dir;
        hasTarget = true;
        return true;
    }

    /// <summary>Ворог дійшов до центру клітинки (перед вибором наступного кроку).</summary>
    protected virtual void OnCellReached(Vector2Int cell) { }

    /// <summary>
    /// Куди йти з клітинки cell: один із 4 напрямків або Vector2Int.zero (стояти).
    /// Базова реалізація — хаотичне блукання.
    /// </summary>
    protected virtual Vector2Int ChooseDirection(Vector2Int cell) => WanderDirection(cell);

    /// <summary>Випадковий вільний напрямок (без розвороту назад, якщо є інший вибір).</summary>
    protected Vector2Int WanderDirection(Vector2Int cell)
    {
        options.Clear();
        foreach (Vector2Int dir in Directions)
            if (Grid.IsWalkable(cell + dir)) options.Add(dir);

        if (options.Count == 0) return Vector2Int.zero;

        if (options.Contains(Direction) && Random.value < keepDirectionChance)
            return Direction;

        if (options.Count > 1) options.Remove(-Direction);
        return options[Random.Range(0, options.Count)];
    }

    void RotateModel()
    {
        if (Direction == Vector2Int.zero) return;
        Quaternion look = Quaternion.LookRotation(new Vector3(Direction.x, 0f, Direction.y), Vector3.up);
        model.rotation = Quaternion.RotateTowards(model.rotation, look, turnSpeed * Time.deltaTime);
    }
}
