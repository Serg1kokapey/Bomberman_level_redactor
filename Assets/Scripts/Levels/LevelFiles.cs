using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// Рівні на диску: вбудовані (Original, Assets/Resources/Levels) і створені в редакторі
/// (Creations, тека UserLevels — див. UserDataPaths).
/// </summary>
public static class LevelFiles
{
    public const string Extension = ".json";
    const string BuiltInResources = "Levels";

    /// <summary>Рівень у списку: назва + звідки читати.</summary>
    public class Entry
    {
        public string Name;
        public bool IsBuiltIn;
        public string Path;          // для користувацьких
        public TextAsset Asset;      // для вбудованих

        public string ReadJson() => IsBuiltIn ? Asset.text : File.ReadAllText(Path);
    }

    /// <summary>Вбудовані рівні (Original), за назвою файлу.</summary>
    public static List<Entry> BuiltIn() =>
        Resources.LoadAll<TextAsset>(BuiltInResources)
            .OrderBy(a => a.name)
            .Select(a => new Entry { Name = a.name, IsBuiltIn = true, Asset = a })
            .ToList();

    /// <summary>Рівні гравця (Creations) з теки UserLevels, за назвою файлу.</summary>
    public static List<Entry> UserLevels() =>
        Directory.GetFiles(UserDataPaths.UserLevels, "*" + Extension)
            .OrderBy(p => p)
            .Select(p => new Entry { Name = System.IO.Path.GetFileNameWithoutExtension(p), IsBuiltIn = false, Path = p })
            .ToList();

    /// <summary>Безпечна назва файлу: без недозволених символів, не порожня.</summary>
    public static string SanitizeName(string name)
    {
        name = (name ?? "").Trim();
        foreach (char c in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        if (name.EndsWith(Extension)) name = name.Substring(0, name.Length - Extension.Length);
        return string.IsNullOrWhiteSpace(name) ? "level" : name;
    }

    public static string PathFor(string name) =>
        System.IO.Path.Combine(UserDataPaths.UserLevels, SanitizeName(name) + Extension);

    public static bool Exists(string name) => File.Exists(PathFor(name));

    /// <summary>Назва, якої ще немає на диску: name, name_2, name_3, …</summary>
    public static string MakeUnique(string name)
    {
        name = SanitizeName(name);
        if (!Exists(name)) return name;
        for (int i = 2; ; i++)
        {
            string candidate = $"{name}_{i}";
            if (!Exists(candidate)) return candidate;
        }
    }

    /// <summary>Записати рівень (перезаписує, якщо файл є — перевіряйте Exists заздалегідь).</summary>
    public static string Save(string name, string json)
    {
        string path = PathFor(name);
        File.WriteAllText(path, json);
        return path;
    }
}
