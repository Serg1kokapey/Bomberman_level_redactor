using UnityEngine;

/// <summary>
/// Вмикає PS1-фільтр на сцені: виставляє глобальні параметри для пост-ефекту (Hidden/Retro/PS1Post)
/// і шейдера об'єктів (Retro/PS1 Lit). Слідкує за налаштуванням «Retro filter».
/// Сцени без цього компонента (редактор рівнів) показуються без фільтра:
/// при вимкненні компонент повертає звичайний вигляд.
///
/// Віртуальна роздільність підлаштовується під екран: один «PS1-піксель» ≈ pixelSize справжніх пікселів,
/// але не менше resolution і не більше maxResolution рядків. Тож у маленькому вікні редактора
/// і на повному екрані 1080p картинка однаково «ретро», а не розсипається на великі кубики.
/// </summary>
public class RetroFilter : MonoBehaviour
{
    [Header("Екран")]
    [Tooltip("Скільки справжніх пікселів екрана займає один «PS1-піксель». Більше — грубіша картинка.")]
    [Range(1f, 6f)] public float pixelSize = 2f;

    [Tooltip("Мінімальна віртуальна висота кадру (маленьке вікно). PS1 — 240.")]
    [Range(120f, 720f)] public float resolution = 270f;

    [Tooltip("Максимальна віртуальна висота кадру (великі екрани, 4K).")]
    [Range(240f, 1440f)] public float maxResolution = 720f;

    [Tooltip("Рівнів яскравості на канал (32 = 5 біт, як 15-бітний колір PS1).")]
    [Range(4f, 256f)] public float colorLevels = 32f;

    [Tooltip("Сила dithering (сітка Байєра 4×4).")]
    [Range(0f, 1f)] public float dither = 0.85f;

    [Header("Геометрія")]
    [Tooltip("Висота сітки, до якої «прилипають» вершини, при мінімальній роздільності (масштабується разом з нею). Менше — сильніше тремтіння.")]
    [Range(60f, 720f)] public float vertexSnap = 220f;

    [Tooltip("Наскільки «пливуть» текстури (афінне накладання, без перспективної корекції).")]
    [Range(0f, 1f)] public float affineTextures = 0.55f;

    static readonly int Amount = Shader.PropertyToID("_RetroAmount");
    static readonly int Resolution = Shader.PropertyToID("_RetroResolution");
    static readonly int ColorLevels = Shader.PropertyToID("_RetroColorLevels");
    static readonly int Dither = Shader.PropertyToID("_RetroDither");
    static readonly int Snap = Shader.PropertyToID("_PS1SnapResolution");
    static readonly int Affine = Shader.PropertyToID("_PS1Affine");

    int appliedHeight;

    /// <summary>Поточна віртуальна висота кадру для цього екрана.</summary>
    public float CurrentResolution => Mathf.Clamp(Screen.height / Mathf.Max(1f, pixelSize), resolution, Mathf.Max(resolution, maxResolution));

    void Update()
    {
        if (Screen.height != appliedHeight) Apply();   // змінили розмір вікна / перейшли на повний екран
    }

    void OnEnable()
    {
        SettingsService.Changed += Apply;
        Apply();
    }

    void OnDisable()
    {
        SettingsService.Changed -= Apply;
        SetOff();
    }

    void OnValidate()
    {
        if (isActiveAndEnabled && Application.isPlaying) Apply();
    }

    public void Apply()
    {
        if (!SettingsService.Current.retroFilter)
        {
            SetOff();
            return;
        }
        appliedHeight = Screen.height;
        float lines = CurrentResolution;
        Shader.SetGlobalFloat(Amount, 1f);
        Shader.SetGlobalFloat(Resolution, lines);
        Shader.SetGlobalFloat(ColorLevels, colorLevels);
        Shader.SetGlobalFloat(Dither, dither);
        Shader.SetGlobalFloat(Snap, vertexSnap * lines / resolution);
        Shader.SetGlobalFloat(Affine, affineTextures);
    }

    /// <summary>Звичайний вигляд (і в редакторі Unity поза грою).</summary>
    public static void SetOff()
    {
        Shader.SetGlobalFloat(Amount, 0f);
        Shader.SetGlobalFloat(Snap, 0f);
        Shader.SetGlobalFloat(Affine, 0f);
    }
}
