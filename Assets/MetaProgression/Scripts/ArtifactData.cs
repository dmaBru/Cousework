using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum ArtifactRarity
{
    Standard = 0,
    Powerful = 1
}

[System.Serializable]
public struct ArtifactStatModifierEntry
{
    public StatSystem stat;
    public StatModifierType modifierType;
    public float value;
}

/// <summary>
/// Данные расходуемого артефакта, который открывается за Души в главном меню,
/// покупается у Торговца за очки и перетаскивается на миньона в пуле отряда.
/// </summary>
[CreateAssetMenu(fileName = "Artifact_", menuName = "Tactical/Meta/Artifact Data")]
public class ArtifactData : ScriptableObject
{
    [Header("Идентификация и внешний вид")]
    public string artifactId;
    public string artifactName;
    public Sprite icon;
    [TextArea(2, 3)]
    public string description;
    public ArtifactRarity rarity = ArtifactRarity.Standard;

    [Header("Экономика")]
    [Tooltip("Цена разблокировки в магазине Главного меню (в Душах)")]
    public int soulPrice = 12;
    [Tooltip("Цена покупки у Торговца на глобальной карте (в Очках забега)")]
    public int merchantPointPrice = 20;

    [Header("Модификаторы характеристик")]
    public List<ArtifactStatModifierEntry> modifiers = new List<ArtifactStatModifierEntry>();

    public string GetUniqueId()
    {
        return !string.IsNullOrEmpty(artifactId) ? artifactId : name;
    }

    /// <summary>
    /// Накладывает все модификаторы артефакта на RuntimeUnitStatus.
    /// </summary>
    public void ApplyTo(RuntimeUnitStatus status, object source = null)
    {
        if (status == null || modifiers == null) return;
        object modSource = source ?? this;

        foreach (var entry in modifiers)
        {
            CharacterStat targetStat = status.GetStat(entry.stat);
            if (targetStat == null) continue;
            targetStat.AddModifier(new StatModifier(entry.value, modSource, entry.modifierType));
        }
    }

    /// <summary>
    /// Возвращает форматированное описание плюсов (зелёным) и минусов (красным) для UI.
    /// </summary>
    public string GetFormattedEffectsRichText(bool singleLine = false)
    {
        if (modifiers == null || modifiers.Count == 0) return description;

        // Группируем парный MinDamage + MaxDamage в единую строку "Урон" для читаемости в UI
        var sb = new StringBuilder();
        string sep = singleLine ? "  " : "\n";

        bool hasMinDmg = false;
        bool hasMaxDmg = false;
        ArtifactStatModifierEntry minDmgEntry = default;
        ArtifactStatModifierEntry maxDmgEntry = default;

        foreach (var m in modifiers)
        {
            if (m.stat == StatSystem.MinDamage) { hasMinDmg = true; minDmgEntry = m; }
            else if (m.stat == StatSystem.MaxDamage) { hasMaxDmg = true; maxDmgEntry = m; }
        }

        bool pairedDamage = hasMinDmg && hasMaxDmg &&
                            minDmgEntry.modifierType == maxDmgEntry.modifierType &&
                            Mathf.Approximately(minDmgEntry.value, maxDmgEntry.value);

        bool emittedDamage = false;
        foreach (var entry in modifiers)
        {
            if (pairedDamage && (entry.stat == StatSystem.MinDamage || entry.stat == StatSystem.MaxDamage))
            {
                if (emittedDamage) continue;
                emittedDamage = true;
                AppendFormattedEntry(sb, "Урон", entry.modifierType, entry.value, sep);
                continue;
            }

            AppendFormattedEntry(sb, GetStatDisplayName(entry.stat), entry.modifierType, entry.value, sep);
        }

        return sb.ToString().TrimEnd();
    }

    private static void AppendFormattedEntry(StringBuilder sb, string label, StatModifierType type, float value, string sep)
    {
        if (sb.Length > 0) sb.Append(sep);

        bool isPositive = type == StatModifierType.PercentMult ? value >= 1f : value >= 0f;
        string color = isPositive ? "#66BB6A" : "#EF5350";

        string valStr;
        if (type == StatModifierType.PercentMult)
        {
            valStr = $"×{value:0.##}";
        }
        else
        {
            string sign = value >= 0f ? "+" : "−";
            string suffix = (label == "Уклонение" || label == "Точность") ? "%" : "";
            valStr = $"{sign}{Mathf.Abs(value):0.#}{suffix}";
        }

        sb.Append($"<color={color}>{valStr} {label}</color>");
    }

    private static string GetStatDisplayName(StatSystem stat)
    {
        switch (stat)
        {
            case StatSystem.MaxHP: return "Здоровье";
            case StatSystem.Armor: return "Броня";
            case StatSystem.ActionPoints: return "ОД";
            case StatSystem.Initiative: return "Инициатива";
            case StatSystem.MinDamage: return "Мин. урон";
            case StatSystem.MaxDamage: return "Макс. урон";
            case StatSystem.Accuracy: return "Точность";
            case StatSystem.Evasion: return "Уклонение";
            default: return stat.ToString();
        }
    }
}
