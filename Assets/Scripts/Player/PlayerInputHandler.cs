using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Читає ввід гравця і віддає його іншим компонентам.
/// Решта логіки (рух, бомби) не знає про Input System — лише про цей клас.
/// </summary>
public class PlayerInputHandler : MonoBehaviour
{
    [Tooltip("Дія руху: Player/Move з InputSystem_Actions (WASD або стрілки).")]
    public InputActionReference moveAction;

    [Tooltip("Дія «поставити бомбу»: Player/PlaceBomb (Space).")]
    public InputActionReference placeBombAction;

    [Tooltip("Дія «підірвати бомби» (з бонусом-детонатором): Player/Detonate (E).")]
    public InputActionReference detonateAction;

    /// <summary>Напрямок руху з вводу, кожна вісь у межах -1..1.</summary>
    public Vector2 Move =>
        !Paused && IsValid(moveAction) ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;

    /// <summary>Кнопку бомби натиснули в цьому кадрі.</summary>
    public bool PlaceBombPressed =>
        !Paused && IsValid(placeBombAction) && placeBombAction.action.WasPressedThisFrame();

    /// <summary>Кнопку детонатора натиснули в цьому кадрі.</summary>
    public bool DetonatePressed =>
        !Paused && IsValid(detonateAction) && detonateAction.action.WasPressedThisFrame();

    /// <summary>Гра на паузі або закінчилась (час зупинено) — ввід ігнорується.</summary>
    static bool Paused => Time.timeScale == 0f;

    void OnEnable()
    {
        if (IsValid(moveAction)) moveAction.action.Enable();
        if (IsValid(placeBombAction)) placeBombAction.action.Enable();
        if (IsValid(detonateAction)) detonateAction.action.Enable();
    }

    static bool IsValid(InputActionReference reference) => reference != null && reference.action != null;
}
