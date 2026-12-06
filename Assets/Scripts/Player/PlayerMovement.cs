using UnityEngine;

/// <summary>
/// Рух гравця по сітці в стилі бомбермена.
///
/// - Ходить лише в 4 напрямки, без фізики: прохідність клітинок питає в GridManager.
/// - Біля перешкоди зупиняється в центрі своєї клітинки.
/// - Вирівнювання на поворотах: якщо гравець трохи збоку від лінії, а клітинка попереду вільна,
///   його спершу «підтягує» на лінію, тож він не чіпляється за кути блоків.
/// - Якщо затиснуто дві клавіші (напр. вправо + вгору), пріоритет має поворот,
///   а якщо повернути не можна — рух триває в попередньому напрямку.
/// </summary>
[RequireComponent(typeof(PlayerInputHandler))]
public class PlayerMovement : MonoBehaviour
{
    [Tooltip("Швидкість у клітинках за секунду.")]
    [Min(0.1f)] public float speed = 4f;

    [Tooltip("Модель, яка повертається в бік руху. Порожньо — повертається весь об'єкт.")]
    public Transform model;

    [Tooltip("Швидкість повороту моделі, градусів за секунду.")]
    [Min(0f)] public float turnSpeed = 900f;

    /// <summary>Режим привида (бонус Ghost): можна заходити в стіни, блоки й бомби, але не за межі арени. Керує PlayerPowerUps.</summary>
    [HideInInspector] public bool ghost;

    /// <summary>Множник швидкості (бонус прискорення). Керує ним PlayerPowerUps.</summary>
    [HideInInspector] public float speedMultiplier = 1f;

    const float Epsilon = 0.0001f;
    const float AxisThreshold = 0.5f; // по діагоналі клавіатура дає 0.707 — це теж «натиснуто»

    PlayerInputHandler input;
    GridManager grid;

    /// <summary>Куди дивиться гравець (останній напрямок руху).</summary>
    public Vector2Int Facing { get; private set; } = Vector2Int.down;

    /// <summary>Чи рухався гравець у цьому кадрі.</summary>
    public bool IsMoving { get; private set; }

    /// <summary>Клітинка, в якій зараз гравець.</summary>
    public Vector2Int Cell => grid != null ? grid.WorldToGrid(transform.position) : Vector2Int.zero;

    void Awake()
    {
        input = GetComponent<PlayerInputHandler>();
        if (model == null) model = transform;
    }

    void Start()
    {
        grid = GridManager.Instance;
        if (grid == null)
            Debug.LogError("PlayerMovement: на сцені немає GridManager.", this);
    }

    void Update()
    {
        IsMoving = false;
        if (grid == null || !grid.IsBuilt) return;

        Vector2 raw = input.Move;
        Vector2Int want = new Vector2Int(ToAxis(raw.x), ToAxis(raw.y));

        if (want != Vector2Int.zero)
            Step(want);

        RotateModel();
    }

    // ------------------------------------------------------------------
    // Рух
    // ------------------------------------------------------------------

    void Step(Vector2Int want)
    {
        // Обмежуємо крок пів клітинки, щоб при просіданні FPS не «проскочити» крізь стіну.
        float distance = Mathf.Min(speed * speedMultiplier * Time.deltaTime, 0.5f);
        Vector2 pos = WorldToGridPos(transform.position);

        Vector2Int first = want;
        Vector2Int second = Vector2Int.zero;

        if (want.x != 0 && want.y != 0)
        {
            // Дві клавіші: спершу пробуємо повернути (вісь, перпендикулярну поточному руху).
            bool movingAlongX = Facing.x != 0;
            Vector2Int alongX = new Vector2Int(want.x, 0);
            Vector2Int alongY = new Vector2Int(0, want.y);
            first = movingAlongX ? alongY : alongX;
            second = movingAlongX ? alongX : alongY;
        }

        Vector2Int moved;
        if (TryMove(ref pos, first, distance)) moved = first;
        else if (second != Vector2Int.zero && TryMove(ref pos, second, distance)) moved = second;
        else
        {
            Facing = first; // уперлися — просто дивимось у той бік
            return;
        }

        Facing = moved;
        IsMoving = true;
        transform.position = GridPosToWorld(pos, transform.position.y);
    }

    /// <summary>
    /// Спроба зрушити позицію pos (у координатах сітки) на distance клітинок у напрямку dir.
    /// Повертає false, якщо в цьому напрямку рухатися нікуди.
    /// </summary>
    bool TryMove(ref Vector2 pos, Vector2Int dir, float distance)
    {
        int axis = dir.x != 0 ? 0 : 1;   // 0 — вісь X, 1 — вісь Y сітки
        int side = 1 - axis;             // перпендикулярна вісь
        int sign = dir[axis];

        Vector2Int cell = new Vector2Int(Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.y));
        float toCenter = (cell[axis] - pos[axis]) * sign; // > 0 — центр клітинки ще попереду

        if (!CanEnter(cell + dir))
        {
            // Попереду перешкода: можна лише дійти до центру своєї клітинки.
            if (toCenter <= Epsilon) return false;
            pos[axis] += sign * Mathf.Min(distance, toCenter);
            return true;
        }

        // Попереду вільно: спершу вирівнюємось на лінію (вирівнювання на повороті), потім рухаємось.
        float offset = pos[side] - cell[side];
        if (Mathf.Abs(offset) > Epsilon)
        {
            float shift = Mathf.Min(distance, Mathf.Abs(offset));
            pos[side] -= Mathf.Sign(offset) * shift;
            distance -= shift;
        }

        pos[axis] += sign * distance;
        return true;
    }

    /// <summary>Чи можна зайти в клітинку: звичайно — лише в прохідну; привидом — у будь-яку, крім зовнішньої рамки арени.</summary>
    bool CanEnter(Vector2Int cell)
    {
        if (grid.IsWalkable(cell)) return true;
        return ghost && cell.x > 0 && cell.y > 0 && cell.x < grid.width - 1 && cell.y < grid.height - 1;
    }

    /// <summary>Гравець зараз усередині стіни / блока (можливо лише привидом).</summary>
    public bool InsideSolid
    {
        get
        {
            if (grid == null) return false;
            CellType t = grid.GetCell(Cell);
            return t == CellType.Wall || t == CellType.Breakable;
        }
    }

    // ------------------------------------------------------------------
    // Поворот моделі
    // ------------------------------------------------------------------

    void RotateModel()
    {
        Vector3 look = new Vector3(Facing.x, 0f, Facing.y);
        Quaternion target = Quaternion.LookRotation(look, Vector3.up);
        model.rotation = Quaternion.RotateTowards(model.rotation, target, turnSpeed * Time.deltaTime);
    }

    // ------------------------------------------------------------------
    // Допоміжне
    // ------------------------------------------------------------------

    int ToAxis(float value)
    {
        if (value > AxisThreshold) return 1;
        if (value < -AxisThreshold) return -1;
        return 0;
    }

    /// <summary>Світова позиція → дробові координати сітки (1 одиниця = 1 клітинка).</summary>
    Vector2 WorldToGridPos(Vector3 world)
    {
        Vector3 local = (world - grid.transform.position) / grid.cellSize;
        return new Vector2(local.x, local.z);
    }

    Vector3 GridPosToWorld(Vector2 gridPos, float worldY)
    {
        Vector3 world = grid.transform.position + new Vector3(gridPos.x, 0f, gridPos.y) * grid.cellSize;
        world.y = worldY;
        return world;
    }
}
