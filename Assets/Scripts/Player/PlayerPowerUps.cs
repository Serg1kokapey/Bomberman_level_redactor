using UnityEngine;

/// <summary>
/// Підбирає бонуси, на які наступив гравець, і застосовує їхній ефект.
/// </summary>
[RequireComponent(typeof(PlayerMovement), typeof(PlayerBombPlacer))]
public class PlayerPowerUps : MonoBehaviour
{
    [Header("Межі")]
    [Min(1)] public int maxRange = 8;
    [Min(1)] public int maxBombs = 8;

    [Header("Прискорення")]
    [Tooltip("У скільки разів швидше ходить гравець під прискоренням.")]
    [Min(1f)] public float speedMultiplier = 1.6f;

    [Tooltip("Скільки секунд діє прискорення. Новий бонус оновлює таймер.")]
    [Min(0.1f)] public float speedDuration = 8f;

    [Header("Привид")]
    [Tooltip("Скільки секунд можна проходити крізь стіни. Якщо час вийшов усередині стіни — режим триває, доки гравець з неї не вийде.")]
    [Min(0.1f)] public float ghostDuration = 6f;
    [Tooltip("Напівпрозора «аура» навколо гравця в режимі привида.")]
    public Material ghostAuraMaterial;

    PlayerMovement movement;
    PlayerBombPlacer bombs;
    PowerUpSpawner spawner;
    Renderer[] renderers;
    GameObject aura;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    /// <summary>Скільки секунд ще діє режим привида (0 — не діє).</summary>
    public float GhostTimeLeft { get; private set; }

    /// <summary>Режим привида активний (включно з «дотягуванням», поки гравець усередині стіни).</summary>
    public bool IsGhost => movement != null && movement.ghost;

    /// <summary>Скільки секунд ще діє прискорення (0 — не діє).</summary>
    public float SpeedBoostTimeLeft { get; private set; }

    /// <summary>Гравець підібрав бонус.</summary>
    public event System.Action<PowerUpType> Collected;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        bombs = GetComponent<PlayerBombPlacer>();
        spawner = FindAnyObjectByType<PowerUpSpawner>();
        renderers = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        if (PowerUp.TryGetAt(movement.Cell, out PowerUp powerUp) && powerUp != null)
        {
            Apply(powerUp.type);
            powerUp.Collect();
        }

        if (SpeedBoostTimeLeft > 0f)
        {
            SpeedBoostTimeLeft = Mathf.Max(0f, SpeedBoostTimeLeft - Time.deltaTime);
            movement.speedMultiplier = SpeedBoostTimeLeft > 0f ? speedMultiplier : 1f;
        }

        UpdateGhost();
    }

    // гравець загинув (компонент вимикається) — модель має лишитись видимою
    void OnDisable() => SetGhostVisual(false);

    void UpdateGhost()
    {
        if (GhostTimeLeft > 0f) GhostTimeLeft = Mathf.Max(0f, GhostTimeLeft - Time.deltaTime);
        // час вийшов усередині стіни — лишаємось привидом, доки не вийдемо на вільну клітинку
        bool ghost = GhostTimeLeft > 0f || (movement.ghost && movement.InsideSolid);
        if (ghost != movement.ghost) SetGhostVisual(ghost);
        movement.ghost = ghost;
        if (!ghost) return;

        // мерехтіння: що менше часу, то частіше
        float rate = GhostTimeLeft > 2f ? 3f : 9f;
        bool visible = Mathf.Repeat(Time.time * rate, 1f) < 0.75f;
        foreach (Renderer r in renderers) if (r != null && r.gameObject != aura) r.enabled = visible;
        if (aura != null) aura.transform.localScale = Vector3.one * (1.1f + Mathf.Sin(Time.time * 6f) * 0.05f);
    }

    void SetGhostVisual(bool ghost)
    {
        if (!ghost)
        {
            foreach (Renderer r in renderers) if (r != null) r.enabled = true;
            if (aura != null) Destroy(aura);
            aura = null;
            return;
        }
        if (aura != null || ghostAuraMaterial == null) return;
        aura = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        aura.name = "GhostAura";
        Destroy(aura.GetComponent<Collider>());
        aura.transform.SetParent(transform, false);
        aura.transform.localPosition = Vector3.up * 0.5f;
        var auraRenderer = aura.GetComponent<Renderer>();
        auraRenderer.sharedMaterial = ghostAuraMaterial;
        auraRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, new Color(0.65f, 0.55f, 1f, 0.28f));
        auraRenderer.SetPropertyBlock(block);
    }

    public void Apply(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.BombRange:
                bombs.range = Mathf.Min(bombs.range + 1, maxRange);
                break;
            case PowerUpType.BombCount:
                bombs.maxBombs = Mathf.Min(bombs.maxBombs + 1, maxBombs);
                break;
            case PowerUpType.Speed:
                SpeedBoostTimeLeft = speedDuration;
                movement.speedMultiplier = speedMultiplier;
                break;
            case PowerUpType.Ghost:
                GhostTimeLeft = ghostDuration;
                break;
            case PowerUpType.Detonator:
                // звичайна бомба випадає поруч — щоб за бажанням повернути її
                if (!bombs.Remote && spawner != null) spawner.DropNear(PowerUpType.NormalBomb, movement.Cell);
                bombs.SetRemote(true);
                break;
            case PowerUpType.NormalBomb:
                if (bombs.Remote && spawner != null) spawner.DropNear(PowerUpType.Detonator, movement.Cell);
                bombs.SetRemote(false);
                break;
        }
        AudioManager.Play(Sfx.PowerUp, 1f, 0f);
        Collected?.Invoke(type);
    }
}
