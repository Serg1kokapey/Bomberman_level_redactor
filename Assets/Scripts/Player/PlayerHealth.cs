using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Життя гравця: вогонь вибуху чи дотик ворога вбиває з одного разу.
/// Після смерті гравець не зникає: керування вимикається, персонаж підскакує й падає на спину
/// (анімація йде в ігровому часі — під час кінематографічного сповільнення вона теж повільна).
/// Далі сцену смерті веде GameManager (DeathCinematic) — і лише потім показує екран поразки.
/// </summary>
public class PlayerHealth : MonoBehaviour, IBlastReceiver
{
    [Header("Падіння")]
    [Tooltip("Процедурне падіння моделі при смерті. Вимикає PlayerAnimator, якщо в моделі є анімація смерті.")]
    public bool proceduralFall = true;

    [Tooltip("Висота підскоку перед падінням.")]
    public float hopHeight = 0.45f;
    [Tooltip("Тривалість підскоку, с (ігрового часу).")]
    public float hopTime = 0.22f;
    [Tooltip("Тривалість падіння на спину, с.")]
    public float fallTime = 0.35f;

    /// <summary>Гравець загинув (викликається один раз).</summary>
    public event Action Died;

    public bool IsDead { get; private set; }

    public Vector3 Position => transform.position;

    void OnEnable() => BlastReceivers.Register(this);
    void OnDisable() => BlastReceivers.Unregister(this);

    public void OnBlast() => Die();

    public void Die()
    {
        if (IsDead) return;
        IsDead = true;
        BlastReceivers.Unregister(this);

        // вимикаємо керування, рух, бомби й бонуси
        foreach (Behaviour b in new Behaviour[]
                 {
                     GetComponent<PlayerInputHandler>(), GetComponent<PlayerMovement>(),
                     GetComponent<PlayerBombPlacer>(), GetComponent<PlayerPowerUps>()
                 })
            if (b != null) b.enabled = false;

        Debug.Log("Гравець загинув.", this);
        AudioManager.Play(Sfx.PlayerDeath, 1f, 0f);
        Died?.Invoke();
        if (proceduralFall) StartCoroutine(Fall());
    }

    IEnumerator Fall()
    {
        var movement = GetComponent<PlayerMovement>();
        Transform model = movement != null && movement.model != null ? movement.model : transform;
        Vector3 basePos = model.localPosition;
        Quaternion baseRot = model.localRotation;

        // підскок з легким відхиленням назад
        for (float t = 0f; t < hopTime; t += Time.deltaTime)
        {
            float k = t / hopTime;
            model.localPosition = basePos + Vector3.up * (Mathf.Sin(k * Mathf.PI * 0.5f) * hopHeight);
            model.localRotation = baseRot * Quaternion.Euler(-25f * k, 0f, 0f);
            yield return null;
        }

        // падіння на спину (прискорено, як під дією ваги)
        for (float t = 0f; t < fallTime; t += Time.deltaTime)
        {
            float k = t / fallTime;
            float eased = k * k;
            model.localPosition = basePos + Vector3.up * (hopHeight * (1f - eased));
            model.localRotation = baseRot * Quaternion.Euler(-25f - 65f * eased, 0f, 0f);
            yield return null;
        }

        // невеликий відскок від землі
        const float bounceTime = 0.2f;
        for (float t = 0f; t < bounceTime; t += Time.deltaTime)
        {
            float k = t / bounceTime;
            model.localPosition = basePos + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.08f);
            yield return null;
        }
        model.localPosition = basePos;
        model.localRotation = baseRot * Quaternion.Euler(-90f, 0f, 0f);
    }
}
