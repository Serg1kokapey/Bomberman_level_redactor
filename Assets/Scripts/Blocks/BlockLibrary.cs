using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Категорія блока: визначає, у яку теку класти його текстуру і де він доступний.</summary>
public enum BlockCategory
{
    Wall,       // незламна стіна
    Breakable,  // зламний блок
    Floor       // плитка підлоги
}

/// <summary>
/// Усі доступні блоки, зібрані з тек з текстурами. Щоб додати новий блок — досить покласти
/// картинку (PNG/JPG) у потрібну теку, і він з'явиться і в редакторі рівнів, і в грі:
///
///   вбудовані:     Assets/Resources/Blocks/{Walls, Breakables, Floors}/назва.png
///   користувацькі: UserBlocks/{Walls, Breakables, Floors}/назва.png  (поруч із грою, див. UserDataPaths)
///
/// Id блока — ім'я файлу без розширення (саме його записує JSON рівня).
/// Матеріал для кожної текстури створюється автоматично з шаблону Resources/Blocks/BlockMaterial.
/// </summary>
public static class BlockLibrary
{
    public class Block
    {
        public string Id;
        public string DisplayName;
        public BlockCategory Category;
        public Texture2D Texture;
        public Material Material;
        public bool IsUserBlock;
    }

    const string ResourcesRoot = "Blocks";
    static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg" };

    static readonly Dictionary<BlockCategory, List<Block>> blocks = new Dictionary<BlockCategory, List<Block>>();
    static Material template;
    static bool loaded;

    /// <summary>Назва теки для категорії.</summary>
    public static string FolderName(BlockCategory category) => category switch
    {
        BlockCategory.Wall => "Walls",
        BlockCategory.Breakable => "Breakables",
        _ => "Floors"
    };

    /// <summary>Усі блоки категорії, впорядковані за назвою.</summary>
    public static IReadOnlyList<Block> Get(BlockCategory category)
    {
        EnsureLoaded();
        return blocks[category];
    }

    /// <summary>Блок за id (без урахування регістру) або null.</summary>
    public static Block Find(BlockCategory category, string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (Block b in Get(category))
            if (string.Equals(b.Id, id, StringComparison.OrdinalIgnoreCase)) return b;
        return null;
    }

    /// <summary>
    /// Блок за замовчуванням (коли id не задано або не знайдено): перший вбудований,
    /// а якщо вбудованих немає — перший користувацький.
    /// </summary>
    public static Block Default(BlockCategory category)
    {
        IReadOnlyList<Block> list = Get(category);
        foreach (Block b in list)
            if (!b.IsUserBlock) return b;
        return list.Count > 0 ? list[0] : null;
    }

    /// <summary>Матеріал блока; якщо такого id немає — матеріал блока за замовчуванням.</summary>
    public static Material GetMaterial(BlockCategory category, string id)
    {
        Block b = Find(category, id) ?? Default(category);
        return b?.Material;
    }

    /// <summary>Перечитати теки (наприклад, після того як гравець додав нові текстури).</summary>
    public static void Reload()
    {
        loaded = false;
        EnsureLoaded();
    }

    /// <summary>Скидання на початку кожного запуску гри: у проєкті вимкнено Domain Reload, тож статичні поля
    /// інакше переживають вихід із Play mode разом із посиланнями на вже знищені об'єкти.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        blocks.Clear();
        template = null;
        loaded = false;
    }

    static void EnsureLoaded()
    {
        // матеріали могли бути знищені (вихід із Play mode, вивантаження ресурсів) — тоді перечитуємо
        if (loaded && template != null && AllMaterialsAlive()) return;
        loaded = false;
        loaded = true;

        template = Resources.Load<Material>(ResourcesRoot + "/BlockMaterial");
        if (template == null)
        {
            Debug.LogWarning("BlockLibrary: немає Resources/Blocks/BlockMaterial — беру стандартний URP Lit.");
            template = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        }

        foreach (BlockCategory category in Enum.GetValues(typeof(BlockCategory)))
        {
            var list = new List<Block>();
            blocks[category] = list;

            foreach (Texture2D tex in Resources.LoadAll<Texture2D>(ResourcesRoot + "/" + FolderName(category)))
                AddOrReplace(list, category, tex, isUser: false);

            foreach (Texture2D tex in LoadUserTextures(category))
                AddOrReplace(list, category, tex, isUser: true);

            list.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase));
        }
    }

    static bool AllMaterialsAlive()
    {
        foreach (List<Block> list in blocks.Values)
            foreach (Block b in list)
                if (b.Material == null || b.Texture == null) return false;
        return true;
    }

    static void AddOrReplace(List<Block> list, BlockCategory category, Texture2D tex, bool isUser)
    {
        // користувацька текстура з тим самим ім'ям замінює вбудовану
        list.RemoveAll(b => string.Equals(b.Id, tex.name, StringComparison.OrdinalIgnoreCase));

        var material = new Material(template) { name = $"{FolderName(category)}_{tex.name}" };
        material.SetTexture("_BaseMap", tex);
        material.mainTexture = tex;
        material.SetColor("_BaseColor", Color.white);

        list.Add(new Block
        {
            Id = tex.name,
            DisplayName = MakeDisplayName(tex.name),
            Category = category,
            Texture = tex,
            Material = material,
            IsUserBlock = isUser
        });
    }

    static IEnumerable<Texture2D> LoadUserTextures(BlockCategory category)
    {
        string folder;
        try { folder = UserDataPaths.BlocksFolder(category); }
        catch (Exception e)
        {
            Debug.LogWarning($"BlockLibrary: не вдалося відкрити теку користувацьких блоків: {e.Message}");
            yield break;
        }

        foreach (string path in Directory.GetFiles(folder))
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (Array.IndexOf(ImageExtensions, ext) < 0) continue;

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!tex.LoadImage(File.ReadAllBytes(path)))
            {
                Debug.LogWarning($"BlockLibrary: не вдалося прочитати картинку {path}.");
                continue;
            }
            tex.name = Path.GetFileNameWithoutExtension(path);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            yield return tex;
        }
    }

    /// <summary>"brick_wall" → "Brick wall".</summary>
    static string MakeDisplayName(string id)
    {
        string s = id.Replace('_', ' ').Replace('-', ' ').Trim();
        return s.Length == 0 ? id : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
