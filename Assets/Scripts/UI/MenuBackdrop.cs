using UnityEngine;

/// <summary>
/// Фон головного меню: камера повільно облітає завантажений рівень.
/// </summary>
[RequireComponent(typeof(Camera))]
public class MenuBackdrop : MonoBehaviour
{
    public LevelLoader levelLoader;

    [Tooltip("Швидкість обльоту, градусів за секунду.")]
    public float speed = 5f;

    [Tooltip("Нахил камери, градусів.")]
    [Range(20f, 80f)] public float pitch = 42f;

    [Tooltip("Відстань у розмірах рівня.")]
    public float distanceFactor = 0.95f;

    float angle = 200f;

    void LateUpdate()
    {
        if (levelLoader == null || !levelLoader.IsLoaded) return;
        GridManager grid = levelLoader.grid;
        float size = Mathf.Max(grid.width, grid.height) * grid.cellSize;

        angle += speed * Time.unscaledDeltaTime;
        Quaternion rotation = Quaternion.Euler(pitch, angle, 0f);
        Vector3 center = grid.Center;
        transform.SetPositionAndRotation(center - rotation * Vector3.forward * size * distanceFactor, rotation);
    }
}
