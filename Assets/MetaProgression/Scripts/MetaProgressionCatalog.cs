using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SpellShopEntry
{
    public string spellId;
    public AbilityData ability;
    public int soulPrice = 18;
    [TextArea(2, 3)]
    public string shopSummary;

    public string GetUniqueId()
    {
        if (!string.IsNullOrEmpty(spellId)) return spellId;
        return ability != null ? ability.name : string.Empty;
    }
}

/// <summary>
/// Глобальный каталог открываемых за Души заклинаний Некроманта и артефактов.
/// Хранится в Resources/MetaProgressionCatalog для доступа из всех сцен.
/// </summary>
[CreateAssetMenu(fileName = "MetaProgressionCatalog", menuName = "Tactical/Meta/Meta Progression Catalog")]
public class MetaProgressionCatalog : ScriptableObject
{
    public const string ResourcePath = "MetaProgressionCatalog";

    [Header("Иконка валюты Души")]
    public Sprite soulIcon;

    [Header("Заклинания Некроманта для открытия в Главном меню")]
    public List<SpellShopEntry> unlockableSpells = new List<SpellShopEntry>();

    [Header("Артефакты для открытия в Главном меню")]
    public List<ArtifactData> unlockableArtifacts = new List<ArtifactData>();

    private static MetaProgressionCatalog cached;

    public static MetaProgressionCatalog Load(bool forceReload = false)
    {
        if (cached == null || forceReload)
        {
            cached = Resources.Load<MetaProgressionCatalog>(ResourcePath);
        }
        return cached;
    }
}
