using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Головне меню: Play (вибір рівня), How to play, Level editor, Settings, Exit.
/// Esc у підменю повертає на головний екран.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    public GameObject mainPanel;
    public LevelSelectPanel levelSelect;
    public SettingsPanel settingsPanel;
    public HowToPlayPanel howToPlay;

    void Start()
    {
        if (levelSelect != null) levelSelect.Closed += ShowMain;
        if (settingsPanel != null) settingsPanel.Closed += ShowMain;
        if (howToPlay != null) howToPlay.Closed += ShowMain;
        ShowMain();
    }

    void OnDestroy()
    {
        if (levelSelect != null) levelSelect.Closed -= ShowMain;
        if (settingsPanel != null) settingsPanel.Closed -= ShowMain;
        if (howToPlay != null) howToPlay.Closed -= ShowMain;
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (levelSelect != null && levelSelect.gameObject.activeSelf) levelSelect.Close();
        else if (settingsPanel != null && settingsPanel.gameObject.activeSelf) settingsPanel.Close();
        else if (howToPlay != null && howToPlay.gameObject.activeSelf) howToPlay.Close();
    }

    // кнопки головного екрана (On Click)

    public void OnPlayPressed() => Show(levelSelect != null ? levelSelect.gameObject : null);

    public void OnLevelEditorPressed()
    {
        EditorSession.Reset(); // з меню — завжди новий рівень
        SceneFlow.ToEditor();
    }

    public void OnHowToPlayPressed() => Show(howToPlay != null ? howToPlay.gameObject : null);

    public void OnSettingsPressed() => Show(settingsPanel != null ? settingsPanel.gameObject : null);

    public void OnExitPressed() => SceneFlow.Quit();

    void ShowMain() => Show(mainPanel);

    void Show(GameObject panel)
    {
        if (mainPanel != null) mainPanel.SetActive(panel == mainPanel);
        if (levelSelect != null) levelSelect.gameObject.SetActive(panel == levelSelect.gameObject);
        if (settingsPanel != null) settingsPanel.gameObject.SetActive(panel == settingsPanel.gameObject);
        if (howToPlay != null) howToPlay.gameObject.SetActive(panel == howToPlay.gameObject);
    }
}
