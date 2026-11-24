using UnityEngine;

/// <summary>
/// Трусіння камери (від вибухів). Сила множиться на налаштування «Camera shake»:
/// 0 у налаштуваннях — трусіння вимкнене.
/// Модель «травми»: кожен поштовх додає травму (0..1), вона згасає з часом,
/// а зсув камери пропорційний травмі в квадраті — слабкі поштовхи ледь помітні, сильні відчутні.
/// </summary>
public class CameraShake : MonoBehaviour
{
    [Tooltip("Максимальний зсув камери при повній травмі, в одиницях світу.")]
    public float maxOffset = 0.35f;

    [Tooltip("Наскільки швидко згасає трусіння (травми за секунду).")]
    public float decay = 1.8f;

    [Tooltip("Частота тремтіння.")]
    public float frequency = 22f;

    static CameraShake instance;
    float trauma;
    Vector3 appliedOffset;
    float seed;

    void OnEnable()
    {
        instance = this;
        seed = Random.value * 100f;
    }

    void OnDisable()
    {
        transform.position -= appliedOffset;
        appliedOffset = Vector3.zero;
        if (instance == this) instance = null;
    }

    /// <summary>Струсонути камеру: amount 0..1 (вибух ≈ 0.5).</summary>
    public static void Add(float amount)
    {
        if (instance == null) return;
        float strength = SettingsService.Current.cameraShake;
        if (strength <= 0f) return;
        instance.trauma = Mathf.Clamp01(instance.trauma + amount * strength);
    }

    void LateUpdate()
    {
        transform.position -= appliedOffset; // повертаємось у базову позицію
        appliedOffset = Vector3.zero;
        if (trauma <= 0f) return;

        trauma = Mathf.Max(0f, trauma - decay * Time.deltaTime);
        float shake = trauma * trauma * maxOffset;
        float t = Time.time * frequency;
        appliedOffset = new Vector3(
            (Mathf.PerlinNoise(seed, t) - 0.5f) * 2f,
            (Mathf.PerlinNoise(seed + 10f, t) - 0.5f) * 2f,
            (Mathf.PerlinNoise(seed + 20f, t) - 0.5f) * 2f) * shake;
        transform.position += appliedOffset;
    }
}
