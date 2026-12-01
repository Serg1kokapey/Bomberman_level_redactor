using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Інтерфейс сцени гри: меню паузи (Esc), налаштування з паузи і екран кінця партії.
///
/// Пауза зупиняє час (Time.timeScale = 0), тож рух, бомби й вороги завмирають.
/// Після тестової гри з редактора кнопки виходу ведуть назад у редактор, а не в меню.
/// </summary>
public class UIManager : MonoBehaviour
{
    public GameManager game;

    [Header("Пауза")]
    public GameObject pauseMenu;

    [Header("Кінець партії")]
    public GameObject endScreen;
    public TMP_Text endTitle;
    public TMP_Text endReason;

    [Header("Налаштування")]
    public SettingsPanel settingsPanel;

    [Tooltip("Написи на кнопках виходу: у тестовій грі вони ведуть у редактор.")]
    public TMP_Text[] exitButtonLabels;

    public Color winColor = new Color(0.30f, 0.85f, 0.48f);
    public Color loseColor = new Color(1f, 0.35f, 0.29f);

    public bool IsPaused { get; private set; }

    void Start()
    {
        if (game == null) game = FindAnyObjectByType<GameManager>();
        if (game != null) game.StateChanged += OnStateChanged;
        if (settingsPanel != null) settingsPanel.Closed += OnSettingsClosed;

        if (pauseMenu != null) pauseMenu.SetActive(false);
        if (endScreen != null) endScreen.SetActive(false);
        if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);

        string exitText = LevelSession.IsTestPlay ? "BACK TO EDITOR" : "MAIN MENU";
        if (exitButtonLabels != null)
            foreach (TMP_Text label in exitButtonLabels)
                if (label != null) label.text = exitText;
    }

    void OnDestroy()
    {
        if (game != null) game.StateChanged -= OnStateChanged;
        if (settingsPanel != null) settingsPanel.Closed -= OnSettingsClosed;
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (settingsPanel != null && settingsPanel.gameObject.activeSelf) settingsPanel.Close();
        else if (game == null || game.CurrentState == GameManager.State.Playing) SetPaused(!IsPaused);
    }

    // ------------------------------------------------------------------
    // Кнопки (призначаються в інспекторі, On Click)
    // ------------------------------------------------------------------

    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public void OnGameResumePressed() => SetPaused(false);

    public void OnGameExitPressed() => SceneFlow.ExitFromGame();

    public void OnRestartPressed() => SceneFlow.RestartGame();

    public void OnSettingsPressed()
    {
        if (settingsPanel == null) return;
        if (pauseMenu != null) pauseMenu.SetActive(false);
        settingsPanel.gameObject.SetActive(true);
    }

    // ------------------------------------------------------------------

    void OnSettingsClosed()
    {
        if (IsPaused && pauseMenu != null) pauseMenu.SetActive(true);
    }

    void SetPaused(bool paused)
    {
        IsPaused = paused;
        if (pauseMenu != null) pauseMenu.SetActive(paused);
        bool ended = game != null && game.CurrentState != GameManager.State.Playing;
        Time.timeScale = paused || ended ? 0f : 1f;
    }

    void OnStateChanged(GameManager.State state)
    {
        IsPaused = false;
        if (pauseMenu != null) pauseMenu.SetActive(false);
        if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
        if (endScreen == null) return;

        bool won = state == GameManager.State.Won;
        endScreen.SetActive(true);
        if (endTitle != null)
        {
            endTitle.text = won ? "VICTORY" : "DEFEAT";
            endTitle.color = won ? winColor : loseColor;
        }
        if (endReason != null) endReason.text = game.EndReason;
    }
}
