using UnityEngine;

/// <summary>
/// Легке «дихання» елемента інтерфейсу (логотипа): плавно збільшується-зменшується
/// і ледь погойдується. Працює в нескейленому часі — і на паузі теж.
/// </summary>
public class UIBreathe : MonoBehaviour
{
    [Tooltip("Наскільки змінюється масштаб (0.03 = ±3%).")]
    public float scaleAmount = 0.03f;
    [Tooltip("Наскільки нахиляється, градусів.")]
    public float tiltDegrees = 1.5f;
    [Tooltip("Секунд на один цикл.")]
    public float period = 3f;

    Vector3 baseScale;

    void Awake() => baseScale = transform.localScale;

    void Update()
    {
        float t = Time.unscaledTime * Mathf.PI * 2f / period;
        transform.localScale = baseScale * (1f + Mathf.Sin(t) * scaleAmount);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * tiltDegrees);
    }
}
