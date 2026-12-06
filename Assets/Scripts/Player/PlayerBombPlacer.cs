using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ставить бомбу в клітинку, де стоїть гравець.
/// Одночасно може бути не більше maxBombs бомб; нову можна поставити, щойно стара вибухне.
/// </summary>
[RequireComponent(typeof(PlayerInputHandler), typeof(PlayerMovement))]
public class PlayerBombPlacer : MonoBehaviour
{
    public Bomb bombPrefab;

    [Tooltip("Дистанційна бомба (бонус-детонатор).")]
    public Bomb remoteBombPrefab;

    /// <summary>Детонатор: бомби вибухають за натисканням, а не за таймером.</summary>
    public bool Remote { get; private set; }

    [Tooltip("Скільки бомб гравець може мати на полі одночасно.")]
    [Min(1)] public int maxBombs = 1;

    [Tooltip("Радіус вибуху в клітинках.")]
    [Min(1)] public int range = 2;

    [Tooltip("Таймер бомби, секунд.")]
    [Min(0.1f)] public float fuseTime = 2.5f;

    readonly List<Bomb> activeBombs = new List<Bomb>();
    PlayerInputHandler input;
    PlayerMovement movement;

    /// <summary>Скільки бомб гравця зараз на полі.</summary>
    public int ActiveCount
    {
        get
        {
            activeBombs.RemoveAll(b => b == null); // вибухлі бомби знищені — прибираємо зі списку
            return activeBombs.Count;
        }
    }

    void Awake()
    {
        input = GetComponent<PlayerInputHandler>();
        movement = GetComponent<PlayerMovement>();
    }

    void Update()
    {
        if (input.PlaceBombPressed) TryPlaceBomb();
        if (Remote && input.DetonatePressed) DetonateAll();
    }

    /// <summary>Поставити бомбу під собою. false — якщо ліміт вичерпано або клітинка зайнята.</summary>
    public bool TryPlaceBomb()
    {
        GridManager grid = GridManager.Instance;
        if (grid == null || !grid.IsBuilt || bombPrefab == null) return false;
        if (ActiveCount >= maxBombs) return false;

        Vector2Int cell = movement.Cell;
        if (grid.GetCell(cell) != CellType.Empty) return false;

        bool remote = Remote && remoteBombPrefab != null;
        GameObject go = grid.Place(cell.x, cell.y, CellType.Bomb, (remote ? remoteBombPrefab : bombPrefab).gameObject);
        Bomb bomb = go.GetComponent<Bomb>();
        if (remote) bomb.ArmRemote(grid, cell, range);
        else bomb.Arm(grid, cell, range, fuseTime);
        activeBombs.Add(bomb);
        AudioManager.Play(Sfx.BombPlace);
        return true;
    }

    /// <summary>Увімкнути / вимкнути детонатор. Без нього вже поставлені бомби знову рахують таймер.</summary>
    public void SetRemote(bool remote)
    {
        Remote = remote;
        if (remote) return;
        activeBombs.RemoveAll(b => b == null);
        foreach (Bomb b in activeBombs)
            if (b.IsRemote) b.MakeTimed(fuseTime);
    }

    /// <summary>Підірвати всі свої дистанційні бомби (у порядку, в якому їх ставили).</summary>
    public void DetonateAll()
    {
        foreach (Bomb b in new List<Bomb>(activeBombs))
            if (b != null && b.IsRemote) b.Explode();
    }
}
