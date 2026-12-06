using UnityEngine;

/// <summary>
/// Перемикає анімації моделі гравця: стоїть (idle) → біжить (run) → смерть (death).
///
/// Працює з будь-якою моделлю з Animator, у контролері якого є стани з назвами
/// idleState / runState / deathState (переходи між ними малювати не треба — скрипт
/// сам плавно перемикає стани через CrossFade).
/// - Біг прискорюється разом із гравцем (бонус швидкості) відносно referenceSpeed.
/// - Смерть: анімація йде в нескейленому часі, тож програється повністю навіть під час
///   сповільнення кінематографічної камери. Процедурне падіння PlayerHealth при цьому вимикається.
/// </summary>
[RequireComponent(typeof(PlayerMovement), typeof(PlayerHealth))]
public class PlayerAnimator : MonoBehaviour
{
    [Tooltip("Animator моделі. Порожньо — береться перший Animator серед дочірніх об'єктів.")]
    public Animator animator;

    [Header("Стани аніматора")]
    public string idleState = "Idle";
    public string runState = "Run";
    [Tooltip("Порожньо — замість анімації смерті гравець падає процедурно (PlayerHealth).")]
    public string deathState = "Death";

    [Header("Налаштування")]
    [Tooltip("Тривалість плавного переходу між анімаціями, секунд.")]
    [Min(0f)] public float crossFade = 0.12f;
    [Tooltip("Швидкість гравця (клітинок/с), за якої анімація бігу йде з нормальною швидкістю.")]
    [Min(0.1f)] public float referenceSpeed = 4f;
    [Tooltip("Швидкість анімації смерті (1 — як у кліпі).")]
    [Min(0.1f)] public float deathSpeed = 1.2f;

    PlayerMovement movement;
    PlayerHealth health;
    bool running;
    bool dead;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;   // гравця рухає PlayerMovement, а не анімація
            if (!string.IsNullOrEmpty(deathState)) health.proceduralFall = false;
        }
        health.Died += OnDied;
    }

    void OnDestroy()
    {
        if (health != null) health.Died -= OnDied;
    }

    void Start()
    {
        if (animator != null) animator.Play(idleState, 0, 0f);
    }

    void Update()
    {
        if (dead || animator == null) return;

        bool moving = movement.enabled && movement.IsMoving;
        if (moving != running)
        {
            running = moving;
            animator.CrossFadeInFixedTime(running ? runState : idleState, crossFade);
        }
        animator.speed = running ? movement.speed * movement.speedMultiplier / referenceSpeed : 1f;
    }

    void OnDied()
    {
        dead = true;
        if (animator == null || string.IsNullOrEmpty(deathState)) return;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.speed = deathSpeed;
        animator.CrossFadeInFixedTime(deathState, crossFade);
    }
}
