using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Імена сцен гри (мають бути в Build Settings).</summary>
public static class SceneNames
{
    public const string MainMenu = "MainMenu";
    public const string Game = "Game";
    public const string LevelEditor = "LevelEditor";
}

/// <summary>
/// Усі переходи між сценами в одному місці: меню → гра, меню → редактор,
/// редактор → тестова гра → назад у редактор.
/// </summary>
public static class SceneFlow
{
    public static void ToMainMenu()
    {
        LevelSession.Clear();
        Load(SceneNames.MainMenu);
    }

    /// <summary>Почати гру на рівні (з меню вибору рівня).</summary>
    public static void PlayLevel(string name, string json)
    {
        LevelSession.Set(name, json, testPlay: false);
        Load(SceneNames.Game);
    }

    /// <summary>Тестова гра з редактора: після неї гравець повертається в редактор.</summary>
    public static void TestPlay(string name, string json)
    {
        LevelSession.Set(name, json, testPlay: true);
        Load(SceneNames.Game);
    }

    /// <summary>Відкрити редактор рівнів (стан редактора зберігається в EditorSession).</summary>
    public static void ToEditor()
    {
        LevelSession.Clear();
        Load(SceneNames.LevelEditor);
    }

    /// <summary>Вийти з гри: після тестової гри — у редактор, інакше — у головне меню.</summary>
    public static void ExitFromGame()
    {
        if (LevelSession.IsTestPlay) ToEditor();
        else ToMainMenu();
    }

    /// <summary>Перезапустити поточну гру на тому самому рівні.</summary>
    public static void RestartGame() => Load(SceneNames.Game);

    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static void Load(string scene)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}
