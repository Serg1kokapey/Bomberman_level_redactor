using UnityEngine;

/// <summary>
/// Наводить камеру гри так, щоб увесь рівень був у кадрі — для мап будь-якого розміру
/// (вбудованих і створених у редакторі). Перераховує, коли змінюється співвідношення сторін вікна.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    public LevelLoader levelLoader;

    [Tooltip("Нахил камери: 90 — строго згори.")]
    [Range(40f, 90f)] public float pitch = 68f;

    [Tooltip("Запас по краях, у клітинках.")]
    [Min(0f)] public float margin = 0.6f;

    [Tooltip("Яку частку висоти екрана зверху зайняла панель гри (GameHUD) — поле кадрується нижче неї.")]
    [Range(0f, 0.3f)] public float topScreenReserve = 0.08f;

    [Tooltip("Висота блоків, щоб у кадр влазили й верхні грані дальніх стін.")]
    public float blockHeight = 1f;

    Camera cam;
    float fittedAspect;

    void Awake() => cam = GetComponent<Camera>();

    void OnEnable()
    {
        if (levelLoader == null) levelLoader = FindAnyObjectByType<LevelLoader>();
        if (levelLoader == null) return;
        levelLoader.Loaded += Fit;
        if (levelLoader.IsLoaded) Fit();
    }

    void OnDisable()
    {
        if (levelLoader != null) levelLoader.Loaded -= Fit;
    }

    void Update()
    {
        if (levelLoader != null && levelLoader.IsLoaded && !Mathf.Approximately(cam.aspect, fittedAspect)) Fit();
    }

    public void Fit()
    {
        GridManager grid = levelLoader.grid;
        float cell = grid.cellSize;
        float width = grid.width * cell + margin * 2f * cell;
        float depth = grid.height * cell + margin * 2f * cell;

        float pitchRad = pitch * Mathf.Deg2Rad;
        // висота «картинки» рівня на екрані: проєкція глибини поля + висоти блоків на нахилену камеру
        float visibleHeight = depth * Mathf.Sin(pitchRad) + blockHeight * Mathf.Cos(pitchRad);

        float tanHalfV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float distV = visibleHeight * 0.5f / tanHalfV / (1f - topScreenReserve);
        float distH = width * 0.5f / (tanHalfV * cam.aspect);
        float distance = Mathf.Max(distV, distH);

        Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
        Vector3 center = grid.Center + Vector3.up * (blockHeight * 0.5f);
        // зсуваємо камеру вгору на половину зарезервованої смуги — поле опускається під панель
        float screenHeight = 2f * distance * tanHalfV;
        Vector3 up = rotation * Vector3.up * (screenHeight * topScreenReserve * 0.5f);
        transform.SetPositionAndRotation(center - rotation * Vector3.forward * distance + up, rotation);
        fittedAspect = cam.aspect;
    }
}
