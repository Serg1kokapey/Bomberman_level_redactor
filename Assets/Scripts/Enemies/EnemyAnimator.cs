using UnityEngine;

/// <summary>
/// Анімації моделі ворога: рух (цикл), атака (коли ворог зловив гравця) і смерть.
///
/// Аніматор має стани з такими назвами: moveState, deathState і (необов'язково) attackState.
/// Швидкість анімації руху підлаштовується під швидкість ворога: за один цикл кліпу
/// ворог проходить cellsPerCycle клітинок — так ноги/стрибки не «ковзають».
/// </summary>
[RequireComponent(typeof(EnemyHealth))]
public class EnemyAnimator : MonoBehaviour
{
    public Animator animator;

    [Header("Стани аніматора")]
    public string moveState = "Move";
    public string attackState = "";
    public string deathState = "Death";
    [Tooltip("Стан бігу під час переслідування (EnemyChaser з радіусом агресії). Порожньо — завжди moveState.")]
    public string chaseState = "";
    [Tooltip("Довжина кліпу бігу, с.")]
    public float chaseClipLength = 0.67f;

    [Header("Рух")]
    [Tooltip("Довжина кліпу руху в секундах (заповнюється при створенні префаба).")]
    public float moveClipLength = 1f;
    [Tooltip("Скільки клітинок ворог проходить за один цикл анімації руху.")]
    public float cellsPerCycle = 1f;

    EnemyHealth health;
    EnemyMovement movement;
    bool dead;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        health = GetComponent<EnemyHealth>();
        movement = GetComponent<EnemyMovement>();
        health.Died += OnDied;
        if (movement is EnemyChaser chaser && !string.IsNullOrEmpty(chaseState)) chaser.ChasingChanged += OnChasingChanged;
    }

    void Start()
    {
        if (animator == null) return;
        animator.Play(moveState, 0, Random.value);   // вороги не синхронні між собою
        UpdateSpeed();
    }

    void OnDestroy()
    {
        if (health != null) health.Died -= OnDied;
        if (movement is EnemyChaser chaser) chaser.ChasingChanged -= OnChasingChanged;
    }

    bool chasing;

    void OnChasingChanged(bool value)
    {
        if (dead || animator == null) return;
        chasing = value;
        animator.CrossFadeInFixedTime(chasing ? chaseState : moveState, 0.15f);
    }

    void Update()
    {
        if (!dead) UpdateSpeed();
    }

    void UpdateSpeed()
    {
        if (animator == null || movement == null || cellsPerCycle <= 0f) return;
        float clip = chasing ? chaseClipLength : moveClipLength;
        animator.speed = movement.speed * clip / cellsPerCycle;
    }

    /// <summary>Ворог дістав гравця.</summary>
    public void PlayAttack()
    {
        if (dead || animator == null || string.IsNullOrEmpty(attackState)) return;
        animator.speed = 1f;
        animator.CrossFadeInFixedTime(attackState, 0.08f);
        if (movement != null) movement.enabled = false;
    }

    void OnDied(EnemyHealth _)
    {
        dead = true;
        if (animator == null || string.IsNullOrEmpty(deathState)) return;
        animator.speed = 1f;
        animator.CrossFadeInFixedTime(deathState, 0.08f);
    }
}
