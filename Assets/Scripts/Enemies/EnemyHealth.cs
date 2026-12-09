using System;
using UnityEngine;

/// <summary>
/// Життя ворога: вогонь вибуху вбиває з одного дотику.
/// Після смерті ворог зупиняється, програє анімацію смерті (EnemyAnimator)
/// і зникає через deathDuration секунд. Мертвий ворог уже не рахується живим
/// і не може вбити гравця.
/// </summary>
public class EnemyHealth : MonoBehaviour, IBlastReceiver
{
    [Tooltip("Скільки секунд видно анімацію смерті, перш ніж ворог зникне.")]
    [Min(0f)] public float deathDuration = 1.2f;

    /// <summary>Ворог загинув (викликається один раз).</summary>
    public event Action<EnemyHealth> Died;

    public bool IsDead { get; private set; }

    /// <summary>Будь-який ворог загинув (для ефектів).</summary>
    public static event Action<EnemyHealth> AnyDied;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => AnyDied = null;

    public Vector3 Position => transform.position;

    void OnEnable() => BlastReceivers.Register(this);
    void OnDisable() => BlastReceivers.Unregister(this);

    public void OnBlast() => Die();

    public void Die()
    {
        if (IsDead) return;
        IsDead = true;

        BlastReceivers.Unregister(this);
        if (TryGetComponent(out EnemyMovement movement)) movement.enabled = false;
        if (TryGetComponent(out EnemyAttack attack)) attack.enabled = false;

        Debug.Log($"Ворог {name} знищений.", this);
        AudioManager.Play(Sfx.EnemyDeath);
        Died?.Invoke(this);
        AnyDied?.Invoke(this);
        Destroy(gameObject, deathDuration);
    }
}
