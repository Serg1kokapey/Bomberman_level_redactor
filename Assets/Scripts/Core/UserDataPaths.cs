using System.IO;
using UnityEngine;

/// <summary>
/// Де лежать файли гравця: власні рівні (UserLevels) і власні текстури блоків (UserBlocks).
///
/// За замовчуванням — поруч із грою (у редакторі Unity це тека проєкту, у збірці — тека з .exe),
/// щоб їх легко було знайти й поповнювати. Якщо туди писати не можна (наприклад, гра встановлена
/// в Program Files) — використовується Application.persistentDataPath.
/// </summary>
public static class UserDataPaths
{
    static string root;

    /// <summary>Коренева тека для UserLevels і UserBlocks.</summary>
    public static string Root => root ??= ResolveRoot();

    /// <summary>Тека з рівнями, створеними в редакторі.</summary>
    public static string UserLevels => Ensure(Path.Combine(Root, "UserLevels"));

    /// <summary>Тека з власними текстурами блоків (підтеки Walls, Breakables, Floors).</summary>
    public static string UserBlocks => Ensure(Path.Combine(Root, "UserBlocks"));

    /// <summary>Тека з власними текстурами для конкретної категорії блоків.</summary>
    public static string BlocksFolder(BlockCategory category) =>
        Ensure(Path.Combine(UserBlocks, BlockLibrary.FolderName(category)));

    static string ResolveRoot()
    {
        string nextToGame = Path.GetDirectoryName(Application.dataPath);
        if (!string.IsNullOrEmpty(nextToGame) && IsWritable(nextToGame)) return nextToGame;
        return Application.persistentDataPath;
    }

    static bool IsWritable(string folder)
    {
        try
        {
            string probe = Path.Combine(folder, ".write_test");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch
        {
            return false;
        }
    }

    static string Ensure(string folder)
    {
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
        return folder;
    }
}
