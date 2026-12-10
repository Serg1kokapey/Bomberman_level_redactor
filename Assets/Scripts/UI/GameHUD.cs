using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Панель гри вгорі екрана: час, бомби, сила вогню, прискорення і вороги — іконками-знімками моделей
/// (Resources/Icons, меню Bomberman → Render Icons), а не текстом.
///
///  ⏱ 2:45   — час; з 30 с жовтіє, з 10 с червоний і пульсує.
///  💣 ●●○    — скільки бомб можна поставити (яскраві — вільні, тьмяні — вже на полі).
///  🔥 ×3     — радіус вибуху.
///  💣 E      — з детонатором міні-бомби стають червоними, а поруч підказка клавіші E.
///  👟 5      — прискорення: світиться з таймером, поки діє, інакше тьмяне.
///  👻 4      — режим привида (крізь стіни), так само з таймером.
///  👾 ×3     — живі вороги; коли їх нема — іконка виходу «EXIT!».
/// Значення, що змінилось, коротко «підстрибує».
/// UI будується кодом при старті — у сцені лише цей компонент з посиланнями на спрайти й шрифт.
/// </summary>
public class GameHUD : MonoBehaviour
{
    [Header("Стиль")]
    public Sprite panelSprite;
    public Sprite slotSprite;
    public TMP_FontAsset font;
    public Material fontMaterial;
    [Tooltip("Масштаб усієї панелі.")]
    public float scale = 1f;

    [Header("Кольори")]
    public Color textColor = new Color(1f, 0.95f, 0.82f);
    public Color warnColor = new Color(1f, 0.78f, 0.2f);
    public Color dangerColor = new Color(1f, 0.32f, 0.26f);
    public Color goodColor = new Color(0.45f, 1f, 0.55f);

    const int MaxPips = 8;

    GameManager game;
    PlayerBombPlacer bombs;
    PlayerPowerUps powerUps;
    EnemySpawner enemies;

    RectTransform root;
    TMP_Text timeText, rangeText, speedText, ghostText, enemyText, detonateHint;
    Image speedIcon, ghostIcon, enemyIcon;
    Sprite bombSprite, remoteSprite;
    bool lastRemote;
    bool lastGhost;
    RectTransform timeSlot, bombSlot, rangeSlot, speedSlot, ghostSlot, enemySlot;
    readonly List<Image> pips = new List<Image>();
    Sprite enemySprite, exitSprite;

    int lastSeconds = -1, lastFree = -1, lastMax = -1, lastRange = -1, lastEnemies = -1;
    bool lastBoost;
    readonly Dictionary<RectTransform, float> punches = new Dictionary<RectTransform, float>();

    void Awake() => Build();

    void Start()
    {
        game = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        enemies = FindAnyObjectByType<EnemySpawner>();
    }

    // ==================================================================
    // Побудова
    // ==================================================================

    void Build()
    {
        var canvasGo = new GameObject("HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -10;                 // меню паузи й екран кінця — поверх панелі
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        root = NewRect("Bar", canvasGo.transform);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = new Vector2(0f, -14f);
        root.localScale = Vector3.one * scale;
        var bg = root.gameObject.AddComponent<Image>();
        bg.sprite = panelSprite; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 1.6f;
        var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 14, 14);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var fitter = root.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        timeSlot = Slot("Time", Icon("clock"), out _, 200f);
        timeText = Label(timeSlot, "3:00", 44f);

        bombSlot = Slot("Bombs", null, out _, -1f);   // іконками тут є самі міні-бомби
        var pipRow = NewRect("Pips", bombSlot);
        var pipLayout = pipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        pipLayout.spacing = -12f;
        pipLayout.childAlignment = TextAnchor.MiddleLeft;
        pipLayout.childControlWidth = pipLayout.childControlHeight = true;
        pipLayout.childForceExpandWidth = pipLayout.childForceExpandHeight = false;
        bombSprite = Icon("bomb");
        remoteSprite = Icon("bomb_remote");
        for (int i = 0; i < MaxPips; i++)
        {
            var pip = NewRect("Pip", pipRow).gameObject.AddComponent<Image>();
            pip.sprite = bombSprite; pip.preserveAspect = true;
            var le = pip.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.preferredHeight = 60f;
            pips.Add(pip);
        }

        detonateHint = Label(bombSlot, "[E]", 26f);
        detonateHint.color = new Color(1f, 0.45f, 0.4f);
        detonateHint.GetComponent<LayoutElement>().flexibleWidth = 0f;
        detonateHint.gameObject.SetActive(false);

        rangeSlot = Slot("Range", Icon("fire"), out _, 150f);
        rangeText = Label(rangeSlot, "×2", 40f);

        speedSlot = Slot("Speed", Icon("powerup_speed"), out speedIcon, 150f);
        speedText = Label(speedSlot, "", 40f);

        ghostSlot = Slot("Ghost", Icon("powerup_ghost"), out ghostIcon, 150f);
        ghostText = Label(ghostSlot, "", 40f);

        enemySprite = Icon("enemy_slime");
        exitSprite = Icon("exit");
        enemySlot = Slot("Enemies", enemySprite, out enemyIcon, 190f);
        enemyText = Label(enemySlot, "×0", 40f);
    }

    RectTransform Slot(string name, Sprite icon, out Image iconImage, float width)
    {
        RectTransform slot = NewRect(name, root);
        var img = slot.gameObject.AddComponent<Image>();
        img.sprite = slotSprite; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1.2f;
        var le = slot.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 78f;
        if (width > 0f) le.preferredWidth = width;
        var h = slot.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(6, 16, 2, 2);
        h.spacing = 4f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        if (icon == null) { iconImage = null; h.padding = new RectOffset(10, 14, 2, 2); return slot; }
        iconImage = NewRect("Icon", slot).gameObject.AddComponent<Image>();
        iconImage.sprite = icon; iconImage.preserveAspect = true;
        var ile = iconImage.gameObject.AddComponent<LayoutElement>();
        ile.preferredWidth = ile.preferredHeight = 74f;
        return slot;
    }

    TMP_Text Label(RectTransform slot, string text, float size)
    {
        var t = NewRect("Value", slot).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        if (fontMaterial != null) t.fontSharedMaterial = fontMaterial;
        t.text = text; t.fontSize = size; t.color = textColor;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        var le = t.gameObject.AddComponent<LayoutElement>();
        le.flexibleWidth = 1f;
        return t;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Sprite Icon(string name) => Resources.Load<Sprite>("Icons/" + name);

    // ==================================================================
    // Оновлення
    // ==================================================================

    void Update()
    {
        if (game == null) return;
        if (bombs == null && game.Player != null)
        {
            bombs = game.Player.GetComponent<PlayerBombPlacer>();
            powerUps = game.Player.GetComponent<PlayerPowerUps>();
        }

        UpdateTime();
        UpdateBombs();
        UpdateSpeed();
        UpdateGhost();
        UpdateEnemies();
        UpdatePunches();
    }

    void UpdateTime()
    {
        int seconds = Mathf.CeilToInt(game.TimeLeft);
        if (seconds != lastSeconds)
        {
            timeText.text = $"{seconds / 60}:{seconds % 60:00}";
            if (seconds <= 10 && lastSeconds > seconds && game.CurrentState == GameManager.State.Playing)
            {
                Punch(timeSlot);
                if (GameFeel.Instance != null && GameFeel.Instance.lowTimeTicks) AudioManager.Play(Sfx.Click, 0.7f, 0f);
            }
            lastSeconds = seconds;
        }
        timeText.color = seconds <= 10 ? Color.Lerp(dangerColor, Color.white, Mathf.PingPong(Time.unscaledTime * 3f, 0.5f))
                       : seconds <= 30 ? warnColor : textColor;
    }

    void UpdateBombs()
    {
        if (bombs == null) return;
        int max = Mathf.Min(bombs.maxBombs, MaxPips);
        int free = Mathf.Max(0, bombs.maxBombs - bombs.ActiveCount);
        bool remote = bombs.Remote;
        if (max != lastMax || free != lastFree || remote != lastRemote)
        {
            if ((max > lastMax && lastMax >= 0) || remote != lastRemote) Punch(bombSlot);
            Sprite sprite = remote && remoteSprite != null ? remoteSprite : bombSprite;
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].sprite = sprite;
                pips[i].gameObject.SetActive(i < max);
                pips[i].color = i < free ? Color.white : new Color(0.35f, 0.38f, 0.55f, 0.55f);
            }
            detonateHint.gameObject.SetActive(remote);
            lastMax = max; lastFree = free; lastRemote = remote;
        }

        int range = bombs.range;
        if (range != lastRange)
        {
            rangeText.text = "×" + range;
            if (lastRange >= 0) Punch(rangeSlot);
            lastRange = range;
        }
    }

    void UpdateSpeed()
    {
        float left = powerUps != null ? powerUps.SpeedBoostTimeLeft : 0f;
        bool boost = left > 0f;
        speedIcon.color = boost ? Color.white : new Color(0.4f, 0.43f, 0.6f, 0.6f);
        speedText.text = boost ? Mathf.CeilToInt(left).ToString() : "—";
        speedText.color = boost ? goodColor : new Color(0.55f, 0.58f, 0.75f);
        if (boost && !lastBoost) Punch(speedSlot);
        lastBoost = boost;
    }

    void UpdateGhost()
    {
        bool ghost = powerUps != null && powerUps.IsGhost;
        float left = powerUps != null ? powerUps.GhostTimeLeft : 0f;
        ghostIcon.color = ghost ? Color.white : new Color(0.4f, 0.43f, 0.6f, 0.6f);
        ghostText.text = ghost ? Mathf.Max(1, Mathf.CeilToInt(left)).ToString() : "—";
        ghostText.color = ghost ? new Color(0.78f, 0.7f, 1f) : new Color(0.55f, 0.58f, 0.75f);
        if (ghost && !lastGhost) Punch(ghostSlot);
        lastGhost = ghost;
    }

    void UpdateEnemies()
    {
        if (enemies == null) return;
        int alive = enemies.AliveCount;
        if (alive == lastEnemies) return;
        bool none = alive == 0;
        enemyIcon.sprite = none && exitSprite != null ? exitSprite : enemySprite;
        enemyText.text = none ? "EXIT!" : "×" + alive;
        enemyText.color = none ? goodColor : textColor;
        if (lastEnemies >= 0) Punch(enemySlot);
        lastEnemies = alive;
    }

    void Punch(RectTransform target) => punches[target] = 0f;

    void UpdatePunches()
    {
        if (punches.Count == 0) return;
        var done = new List<RectTransform>();
        var keys = new List<RectTransform>(punches.Keys);
        foreach (RectTransform t in keys)
        {
            float age = punches[t] + Time.unscaledDeltaTime;
            punches[t] = age;
            const float time = 0.3f;
            float k = Mathf.Clamp01(age / time);
            t.localScale = Vector3.one * (1f + Mathf.Sin(k * Mathf.PI) * 0.18f * (1f - k * 0.5f));
            if (k >= 1f) { t.localScale = Vector3.one; done.Add(t); }
        }
        foreach (RectTransform t in done) punches.Remove(t);
    }
}
