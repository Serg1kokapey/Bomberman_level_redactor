using UnityEngine;

/// <summary>
/// Форма блоків, щоб стіни й зламні блоки розрізнялись незалежно від текстур
/// (зокрема власних текстур гравця з теки UserBlocks):
///  • зламний блок трохи менший за клітинку (щілини між сусідами) і трохи нижчий — «окремі ящики»;
///  • стіна — суцільна, на всю клітинку, з темною «кришкою» зверху (потемніла версія її ж текстури).
/// Однаково застосовується в грі (LevelLoader) і в редакторі рівнів (EditorGridView).
/// Блок — це об'єкт із сіткою-кубом 1×1×1, центр якого стоїть на висоті 0.5 над підлогою.
/// </summary>
public static class BlockShape
{
    /// <summary>Ширина зламного блока (частка клітинки).</summary>
    public const float BreakableWidth = 0.86f;
    /// <summary>Висота зламного блока (частка клітинки).</summary>
    public const float BreakableHeight = 0.9f;
    /// <summary>Товщина кришки стіни.</summary>
    public const float CapHeight = 0.1f;
    /// <summary>Наскільки темніша кришка за саму стіну (множник кольору матеріалу).</summary>
    public static readonly Color CapTint = new Color(0.6f, 0.61f, 0.68f, 1f);

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    // темна копія кожного матеріалу стіни — створюється один раз на матеріал
    static readonly System.Collections.Generic.Dictionary<Material, Material> capMaterials =
        new System.Collections.Generic.Dictionary<Material, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => capMaterials.Clear();

    /// <summary>Верх зламного блока над підлогою (для позначок зверху, напр. схованого виходу в редакторі).</summary>
    public static float BreakableTop => BreakableHeight;

    /// <summary>Зробити блок «зламним»: вужчим і нижчим, низ — на підлозі.</summary>
    public static void ShapeBreakable(Transform block)
    {
        Vector3 s = block.localScale;
        block.localScale = new Vector3(s.x * BreakableWidth, s.y * BreakableHeight, s.z * BreakableWidth);
        block.position -= Vector3.up * ((1f - BreakableHeight) * 0.5f * s.y);
    }

    /// <summary>Додати стіні кришку зверху: той самий куб і матеріал, але темніший і тонкий.</summary>
    public static GameObject AddWallCap(Transform wall)
    {
        var source = wall.GetComponent<MeshFilter>();
        var sourceRenderer = wall.GetComponent<MeshRenderer>();
        if (source == null || sourceRenderer == null) return null;

        var cap = new GameObject("Cap");
        cap.transform.SetParent(wall, false);
        // локальні координати куба: верх на +0.5; кришка лежить поверх і трохи його підіймає
        cap.transform.localPosition = new Vector3(0f, 0.5f + CapHeight * 0.5f, 0f);
        cap.transform.localScale = new Vector3(1f, CapHeight, 1f);
        cap.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
        var r = cap.AddComponent<MeshRenderer>();
        r.sharedMaterial = CapMaterial(sourceRenderer.sharedMaterial);
        return cap;
    }

    /// <summary>Затемнена копія матеріалу стіни для кришки (кешується).</summary>
    public static Material CapMaterial(Material wall)
    {
        if (wall == null) return null;
        if (capMaterials.TryGetValue(wall, out Material cached) && cached != null) return cached;
        var dark = new Material(wall) { name = wall.name + " (cap)" };
        if (dark.HasProperty(BaseColor)) dark.SetColor(BaseColor, wall.GetColor(BaseColor) * CapTint);
        capMaterials[wall] = dark;
        return dark;
    }
}
