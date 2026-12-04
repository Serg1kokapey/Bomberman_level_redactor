using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// «Відчуття» гри: дрібні ефекти, що додають ударам ваги. Кожен ефект вмикається окремою галочкою
/// в інспекторі (об'єкт GameFeel у сцені Game) — будь-який можна вимкнути, нічого не ламаючи.
///
/// Ефекти:
///  • Hit Stop        — гра на мить «завмирає» у момент вибуху (сильніше від великих вибухів).
///  • Explosion Flash — спалах помаранчевого світла в центрі вибуху.
///  • Fov Punch       — камера коротко «смикається» вперед від вибуху.
///  • Block Debris    — зруйнований блок розлітається на уламки з його ж текстурою.
///  • Enemy Poof      — коли ворог гине, з нього вилітають кульки-«хмаринки».
///  • Power Up Text   — над гравцем спливає напис підібраного бонуса (+1 BOMB, +1 FIRE, SPEED!, GHOST!…).
///  • Low Time Ticks  — останні 10 секунд таймер тікає щосекунди (сам таймер червоніє в GameHUD).
/// Поява бомби з «сплющенням» вимикається на префабі бомби (Bomb → Spawn Pop).
/// </summary>
public class GameFeel : MonoBehaviour
{
    public static GameFeel Instance { get; private set; }

    [Header("Ефекти (можна вимикати)")]
    public bool hitStop = true;
    public bool explosionFlash = true;
    public bool fovPunch = true;
    public bool blockDebris = true;
    public bool enemyPoof = true;
    public bool powerUpText = true;
    public bool lowTimeTicks = true;

    [Header("Ресурси")]
    [Tooltip("Прозорий unlit-матеріал для кульок ефектів.")]
    public Material effectMaterial;
    public TMP_FontAsset font;
    public Material fontMaterial;

    [Header("Сила ефектів")]
    [Tooltip("Максимальна тривалість «завмирання», с реального часу.")]
    public float hitStopMax = 0.07f;
    public float flashIntensity = 7f;
    public float fovPunchDegrees = 2.5f;
    [Range(3, 20)] public int debrisCount = 9;

    Camera cam;
    Coroutine hitStopRoutine, fovRoutine;
    float baseFov;
    PlayerPowerUps powerUps;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    void Awake() => Instance = this;

    void OnEnable()
    {
        Bomb.Exploded += OnExploded;
        EnemyHealth.AnyDied += OnEnemyDied;
        if (GridManager.Instance != null) GridManager.Instance.BlockBreaking += OnBlockBreaking;
    }

    void Start()
    {
        cam = Camera.main;
        if (cam != null) baseFov = cam.fieldOfView;
        if (GridManager.Instance != null)
        {
            GridManager.Instance.BlockBreaking -= OnBlockBreaking;
            GridManager.Instance.BlockBreaking += OnBlockBreaking;
        }
    }

    void OnDisable()
    {
        Bomb.Exploded -= OnExploded;
        EnemyHealth.AnyDied -= OnEnemyDied;
        if (GridManager.Instance != null) GridManager.Instance.BlockBreaking -= OnBlockBreaking;
        if (powerUps != null) powerUps.Collected -= OnPowerUp;
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        // гравець створюється після завантаження рівня — підписуємось, щойно він з'явився
        if (powerUps == null && GameManager.Instance != null && GameManager.Instance.Player != null)
        {
            powerUps = GameManager.Instance.Player.GetComponent<PlayerPowerUps>();
            if (powerUps != null) powerUps.Collected += OnPowerUp;
        }
    }

    static bool Playing => GameManager.Instance == null || GameManager.Instance.CurrentState == GameManager.State.Playing;

    // ==================================================================
    // Вибух
    // ==================================================================

    void OnExploded(Vector3 center, int cells)
    {
        float power = Mathf.Clamp01(cells / 12f);

        if (hitStop && Playing && Mathf.Approximately(Time.timeScale, 1f))
        {
            if (hitStopRoutine != null) StopCoroutine(hitStopRoutine);
            hitStopRoutine = StartCoroutine(HitStop(Mathf.Lerp(hitStopMax * 0.5f, hitStopMax, power)));
        }
        if (explosionFlash) StartCoroutine(Flash(center, power));
        if (fovPunch && Playing && cam != null)
        {
            if (fovRoutine != null) StopCoroutine(fovRoutine);
            fovRoutine = StartCoroutine(FovPunch(fovPunchDegrees * Mathf.Lerp(0.6f, 1f, power)));
        }
    }

    IEnumerator HitStop(float duration)
    {
        const float frozen = 0.05f;
        Time.timeScale = frozen;
        yield return new WaitForSecondsRealtime(duration);
        // повертаємо швидкість, лише якщо за цей час її не змінив хтось інший (пауза, смерть)
        if (Mathf.Approximately(Time.timeScale, frozen) && Playing) Time.timeScale = 1f;
        hitStopRoutine = null;
    }

    IEnumerator Flash(Vector3 center, float power)
    {
        var go = new GameObject("ExplosionFlash");
        go.transform.position = center + Vector3.up * 0.8f;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.62f, 0.25f);
        light.range = Mathf.Lerp(3.5f, 7f, power);
        light.shadows = LightShadows.None;
        const float time = 0.32f;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / time;
            light.intensity = flashIntensity * k * k;
            yield return null;
        }
        Destroy(go);
    }

    IEnumerator FovPunch(float degrees)
    {
        // CameraFit не чіпає FOV, тож повертаємось до збереженого значення
        const float time = 0.28f;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            if (!Playing) break;
            float k = t / time;
            cam.fieldOfView = baseFov - degrees * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f);
            yield return null;
        }
        if (Playing) cam.fieldOfView = baseFov;
        fovRoutine = null;
    }

    // ==================================================================
    // Уламки блока
    // ==================================================================

    void OnBlockBreaking(Vector2Int cell, GameObject block)
    {
        if (!blockDebris || block == null) return;
        Renderer source = block.GetComponentInChildren<Renderer>();
        Material material = source != null ? source.sharedMaterial : null;
        Vector3 center = GridManager.Instance.GridToWorld(cell) + Vector3.up * 0.5f;

        for (int i = 0; i < debrisCount; i++)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(piece.GetComponent<Collider>());
            piece.name = "Debris";
            piece.transform.position = center + Random.insideUnitSphere * 0.3f;
            piece.transform.rotation = Random.rotation;
            piece.transform.localScale = Vector3.one * Random.Range(0.14f, 0.26f);
            var r = piece.GetComponent<Renderer>();
            if (material != null) r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Vector3 velocity = new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(3f, 5.5f), Random.Range(-2.2f, 2.2f));
            StartCoroutine(Fly(piece.transform, velocity, Random.Range(0.55f, 0.8f), true));
        }
    }

    IEnumerator Fly(Transform piece, Vector3 velocity, float life, bool spin)
    {
        Vector3 scale = piece.localScale;
        Vector3 axis = Random.onUnitSphere;
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            if (piece == null) yield break;
            velocity += Vector3.down * 14f * Time.deltaTime;
            Vector3 p = piece.position + velocity * Time.deltaTime;
            if (p.y < 0.05f) { p.y = 0.05f; velocity = new Vector3(velocity.x * 0.5f, -velocity.y * 0.35f, velocity.z * 0.5f); }
            piece.position = p;
            if (spin) piece.Rotate(axis, 720f * Time.deltaTime, Space.World);
            float k = t / life;
            piece.localScale = scale * (k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f);
            yield return null;
        }
        if (piece != null) Destroy(piece.gameObject);
    }

    // ==================================================================
    // Смерть ворога
    // ==================================================================

    void OnEnemyDied(EnemyHealth enemy)
    {
        if (!enemyPoof || effectMaterial == null) return;
        Vector3 center = enemy.transform.position + Vector3.up * 0.45f;
        for (int i = 0; i < 10; i++)
        {
            var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(puff.GetComponent<Collider>());
            puff.name = "Poof";
            puff.transform.position = center;
            var r = puff.GetComponent<Renderer>();
            r.sharedMaterial = effectMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Color color = i % 3 == 0 ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 1f, 1f);
            Vector3 dir = Quaternion.Euler(0f, i * 36f, 0f) * new Vector3(1f, Random.Range(0.3f, 0.9f), 0f);
            StartCoroutine(Puff(puff.transform, r, color, dir * Random.Range(2.2f, 3.2f)));
        }
    }

    IEnumerator Puff(Transform puff, Renderer r, Color color, Vector3 velocity)
    {
        var block = new MaterialPropertyBlock();
        const float life = 0.55f;
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            if (puff == null) yield break;
            float k = t / life;
            velocity *= 1f - 4f * Time.deltaTime;
            puff.position += velocity * Time.deltaTime;
            puff.localScale = Vector3.one * Mathf.Lerp(0.12f, 0.38f, Mathf.Sqrt(k));
            color.a = 1f - k * k;
            block.SetColor(BaseColorId, color);
            r.SetPropertyBlock(block);
            yield return null;
        }
        if (puff != null) Destroy(puff.gameObject);
    }

    // ==================================================================
    // Бонус
    // ==================================================================

    void OnPowerUp(PowerUpType type)
    {
        if (!powerUpText || powerUps == null) return;
        string text; Color color;
        switch (type)
        {
            case PowerUpType.BombCount: text = "+1 BOMB"; color = new Color(0.45f, 0.75f, 1f); break;
            case PowerUpType.BombRange: text = "+1 FIRE"; color = new Color(1f, 0.6f, 0.2f); break;
            case PowerUpType.Ghost: text = "GHOST!"; color = new Color(0.8f, 0.7f, 1f); break;
            case PowerUpType.Detonator: text = "DETONATOR [E]"; color = new Color(1f, 0.4f, 0.35f); break;
            case PowerUpType.NormalBomb: text = "TIMED BOMBS"; color = new Color(0.85f, 0.9f, 1f); break;
            default: text = "SPEED!"; color = new Color(0.45f, 1f, 0.55f); break;
        }
        StartCoroutine(FloatingText(powerUps.transform.position + Vector3.up * 1.3f, text, color));
    }

    IEnumerator FloatingText(Vector3 position, string text, Color color)
    {
        var go = new GameObject("FloatingText");
        go.transform.position = position;
        var tmp = go.AddComponent<TextMeshPro>();
        if (font != null) tmp.font = font;
        if (fontMaterial != null) tmp.fontSharedMaterial = fontMaterial;
        tmp.text = text;
        tmp.fontSize = 5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = new Vector2(6f, 2f);

        const float life = 1f;
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            if (go == null) yield break;
            float k = t / life;
            go.transform.position = position + Vector3.up * (1f - (1f - k) * (1f - k)) * 0.9f;
            if (cam != null) go.transform.rotation = cam.transform.rotation;
            float pop = k < 0.15f ? Mathf.Lerp(0.5f, 1.2f, k / 0.15f) : Mathf.Lerp(1.2f, 1f, Mathf.Clamp01((k - 0.15f) / 0.15f));
            go.transform.localScale = Vector3.one * pop;
            Color c = color; c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            tmp.color = c;
            yield return null;
        }
        Destroy(go);
    }
}
