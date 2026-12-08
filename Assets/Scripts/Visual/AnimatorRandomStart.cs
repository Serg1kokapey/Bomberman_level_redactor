using UnityEngine;

/// <summary>
/// Запускає анімацію з випадкового кадру і з заданою швидкістю —
/// щоб однакові об'єкти поруч (язики полум'я, бомби) не рухались синхронно.
/// </summary>
public class AnimatorRandomStart : MonoBehaviour
{
    public Animator animator;
    [Tooltip("Множник швидкості анімації.")]
    public float speed = 1f;
    [Tooltip("Невеликий випадковий розкид швидкості (±).")]
    [Range(0f, 0.5f)] public float speedJitter = 0.1f;

    void OnEnable()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) return;
        animator.speed = speed * (1f + Random.Range(-speedJitter, speedJitter));
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        animator.Play(state.fullPathHash, 0, Random.value);
    }
}
