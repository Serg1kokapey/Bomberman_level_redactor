using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Каталог матеріалів: текстовий id → матеріал.
/// JSON рівня посилається на матеріали за цими id (поля "material" у legend і "floor").
/// Створення: ПКМ у Project → Create → Bomberman → Block Catalog.
/// </summary>
[CreateAssetMenu(fileName = "BlockCatalog", menuName = "Bomberman/Block Catalog")]
public class BlockCatalog : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public string id;
        public Material material;
    }

    public List<Entry> entries = new List<Entry>();

    /// <summary>Матеріал за id, або null, якщо такого немає.</summary>
    public Material Get(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var e in entries)
            if (e != null && e.id == id) return e.material;
        return null;
    }
}
