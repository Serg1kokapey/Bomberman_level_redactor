using System;
using UnityEngine;

/// <summary>
/// Правила партії: таймер рівня, поразка, перемога і рестарт.
///
/// Поразка — гравець загинув (вогонь або ворог) або вийшов час.
/// Перемога — усі вороги знищені, після чого гравець заходить у відчинені двері.
/// Двері сховані під одним зі зламних блоків (LevelLoader.ExitCell);
/// поки вороги живі, двері зачинені.
///
/// Після кінця партії гра зупиняється (Time.timeScale = 0), рестарт перезавантажує сцену.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum State { Playing, Dying, Won, Lost }

    public static GameManager Instance { get; private set; }

    public LevelLoader levelLoader;
    public PlayerSpawner playerSpawner;
    public EnemySpawner enemySpawner;

    [Tooltip("Кінематографічна сцена смерті гравця (на ігровій камері). Порожньо — одразу екран поразки.")]
    public DeathCinematic deathCinematic;

    [Tooltip("Префаб дверей-виходу.")]
    public ExitDoor exitDoorPrefab;

    [Tooltip("Портал, з якого з'являється гравець на старті рівня.")]
    public SpawnPortal spawnPortalPrefab;

    [Tooltip("Ліміт часу, якщо в JSON рівня немає timeLimit, секунд.")]
    [Min(1f)] public float defaultTimeLimit = 180f;

    public State CurrentState { get; private set; } = State.Playing;

    /// <summary>Скільки секунд лишилось до кінця рівня.</summary>
    public float TimeLeft { get; private set; }

    /// <summary>Чому партія закінчилась (для екрана поразки/перемоги).</summary>
    public string EndReason { get; private set; }

    /// <summary>Чи відчинені двері (усі вороги знищені).</summary>
    public bool ExitOpen { get; private set; }

    /// <summary>Чи двері вже відкриті з-під блока.</summary>
    public bool ExitRevealed =>
        levelLoader.HasExit && levelLoader.grid.GetCell(levelLoader.ExitCell) != CellType.Breakable;

    /// <summary>Живий гравець або null.</summary>
    public PlayerHealth Player =>
        playerSpawner != null && playerSpawner.Player != null ? playerSpawner.Player.GetComponent<PlayerHealth>() : null;

    /// <summary>Стан партії змінився (Won / Lost).</summary>
    public event Action<State> StateChanged;

    ExitDoor door;
    SpawnPortal spawnPortal;
    bool levelReady;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("На сцені більше одного GameManager — зайвий видалено.", this);
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnEnable()
    {
        if (levelLoader == null) levelLoader = FindAnyObjectByType<LevelLoader>();
        if (levelLoader == null) return;

        levelLoader.Loaded += OnLevelLoaded;
        if (levelLoader.IsLoaded) OnLevelLoaded();
    }

    void OnDisable()
    {
        if (levelLoader != null) levelLoader.Loaded -= OnLevelLoaded;
    }

    void OnLevelLoaded()
    {
        CurrentState = State.Playing;
        EndReason = null;
        Time.timeScale = 1f;
        TimeLeft = levelLoader.TimeLimit > 0f ? levelLoader.TimeLimit : defaultTimeLimit;

        if (door != null) Destroy(door.gameObject);
        if (levelLoader.HasExit && exitDoorPrefab != null)
        {
            // двері стоять на підлозі під блоком — їх просто не видно, доки блок цілий
            GridManager grid = levelLoader.grid;
            door = Instantiate(exitDoorPrefab, grid.GridToWorld(levelLoader.ExitCell), Quaternion.identity, grid.transform);
            door.name = "ExitDoor";
            door.gameObject.SetActive(ExitRevealed);
        }

        if (spawnPortal != null) Destroy(spawnPortal.gameObject);
        if (spawnPortalPrefab != null && levelLoader.PlayerSpawns.Count > 0)
        {
            GridManager grid = levelLoader.grid;
            spawnPortal = Instantiate(spawnPortalPrefab, grid.GridToWorld(levelLoader.ChosenSpawn), Quaternion.identity, grid.transform);
            spawnPortal.name = "SpawnPortal";
        }

        levelReady = true;
    }

    void Update()
    {
        if (!levelReady || CurrentState != State.Playing) return;

        TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
        if (TimeLeft <= 0f)
        {
            Lose("Time is up");
            return;
        }

        PlayerHealth player = Player;
        if (player == null || player.IsDead)
        {
            BeginDeath(player);
            return;
        }

        ExitOpen = enemySpawner == null || enemySpawner.AliveCount == 0;
        if (door != null)
        {
            // портал вищий за блок — показуємо його лише тоді, коли блок над ним зруйновано
            if (door.gameObject.activeSelf != ExitRevealed) door.gameObject.SetActive(ExitRevealed);
            door.SetOpen(ExitOpen);
        }

        if (ExitOpen && ExitRevealed && levelLoader.grid.WorldToGrid(player.Position) == levelLoader.ExitCell)
            Win();
    }

    public void Lose(string reason)
    {
        if (CurrentState != State.Playing && CurrentState != State.Dying) return;
        End(State.Lost, reason);
    }

    /// <summary>
    /// Гравець загинув: спершу кінематографічна сцена (сповільнення, наїзд камери, падіння),
    /// потім екран поразки. Поки триває сцена, стан — Dying: таймер стоїть, пауза недоступна.
    /// </summary>
    void BeginDeath(PlayerHealth player)
    {
        if (CurrentState != State.Playing) return;
        CurrentState = State.Dying;
        AudioManager.StopMusic(0.08f);   // музика обривається одразу, ще до наїзду камери

        if (deathCinematic != null && player != null)
            deathCinematic.Play(player.transform, () => Lose("You were killed"));
        else
            Lose("You were killed");
    }

    public void Win()
    {
        if (CurrentState != State.Playing) return;
        End(State.Won, "All monsters destroyed, exit found");
    }

    void End(State state, string reason)
    {
        CurrentState = state;
        EndReason = reason;
        Time.timeScale = 0f; // зупиняємо гру; UI працює і без часу
        Debug.Log($"Партія закінчилась: {state} ({reason}).", this);
        AudioManager.Play(state == State.Won ? Sfx.Win : Sfx.Lose, 1f, 0f);
        StateChanged?.Invoke(state);
    }

    /// <summary>Почати рівень заново (перезавантажує сцену гри на тому самому рівні).</summary>
    public void Restart() => SceneFlow.RestartGame();

    /// <summary>Вийти: після тестової гри — у редактор, інакше — у головне меню.</summary>
    public void Exit() => SceneFlow.ExitFromGame();
}
