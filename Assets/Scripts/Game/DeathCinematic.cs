using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Кінематографічна смерть гравця: гра плавно сповільнюється, камера наїжджає на гравця
/// крупним планом, він падає — і лише тоді GameManager показує екран поразки.
/// Працює в реальному (unscaled) часі, тож сповільнення гри не сповільнює саму камеру.
/// Вішається на ігрову камеру.
/// </summary>
[RequireComponent(typeof(Camera))]
public class DeathCinematic : MonoBehaviour
{
    [Tooltip("Звичайне наведення камери — на час сцени вимикається.")]
    public CameraFit cameraFit;

    [Header("Сповільнення")]
    [Tooltip("Швидкість гри в найповільніший момент.")]
    [Range(0.02f, 1f)] public float slowMotion = 0.2f;
    [Tooltip("За скільки секунд гра сповільнюється.")]
    public float slowDownTime = 0.35f;

    [Header("Камера")]
    [Tooltip("Куди стає камера відносно гравця.")]
    public Vector3 closeUpOffset = new Vector3(0f, 4.2f, -1.6f);
    [Tooltip("Зсув точки, куди дивиться камера, від центру моделі гравця (0 — герой точно по центру кадру; додатне — герой вище центру).")]
    public float lookBelow = 0f;
    [Tooltip("Кут огляду крупного плану.")]
    public float closeUpFov = 40f;
    [Tooltip("За скільки секунд камера наїжджає.")]
    public float zoomTime = 1.2f;

    [Tooltip("Скільки секунд триває вся сцена до екрана поразки.")]
    public float totalTime = 2.4f;

    public bool IsPlaying { get; private set; }

    public void Play(Transform target, Action onFinished)
    {
        if (IsPlaying) return;
        StartCoroutine(Run(target, onFinished));
    }

    IEnumerator Run(Transform target, Action onFinished)
    {
        IsPlaying = true;
        if (cameraFit != null) cameraFit.enabled = false;

        Camera cam = GetComponent<Camera>();
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        float startFov = cam.fieldOfView;
        Renderer[] renderers = target != null ? target.GetComponentsInChildren<Renderer>() : new Renderer[0];
        Vector3 focus = target != null ? ModelCenter(target, renderers) : transform.position + transform.forward * 10f;

        for (float t = 0f; t < totalTime; t += Time.unscaledDeltaTime)
        {
            Time.timeScale = Mathf.Lerp(1f, slowMotion, Mathf.SmoothStep(0f, 1f, t / slowDownTime));

            // центр моделі (за габаритами) рахуємо щокадру: під час падіння він зміщується,
            // а плавне згладжування прибирає тремтіння
            if (target != null) focus = Vector3.Lerp(focus, ModelCenter(target, renderers), 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            float k = Mathf.SmoothStep(0f, 1f, t / zoomTime);
            Vector3 closePos = focus + closeUpOffset;
            Vector3 lookAt = focus + new Vector3(0f, 0f, -lookBelow);
            Quaternion closeRot = Quaternion.LookRotation(lookAt - closePos, Vector3.up);

            transform.SetPositionAndRotation(Vector3.Lerp(startPos, closePos, k), Quaternion.Slerp(startRot, closeRot, k));
            cam.fieldOfView = Mathf.Lerp(startFov, closeUpFov, k);
            yield return null;
        }

        IsPlaying = false;
        onFinished?.Invoke();
    }

    /// <summary>Центр видимої моделі гравця (будь-якої — і процедурної, і анімованої).</summary>
    static Vector3 ModelCenter(Transform target, Renderer[] renderers)
    {
        bool any = false;
        var bounds = new Bounds();
        foreach (Renderer r in renderers)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (!any) { bounds = r.bounds; any = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return any ? bounds.center : target.position + Vector3.up * 0.45f;
    }
}
