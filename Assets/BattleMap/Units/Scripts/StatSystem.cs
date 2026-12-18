using System.Collections.Generic;
using UnityEngine;

public enum StatSystem
{
    MaxHP,
    Armor,
    ActionPoints,
    Initiative,
    MinDamage,
    MaxDamage,
    Accuracy,
    Evasion
}

public enum StatModifierType
{
    Flat = 0,
    PercentMult = 1
}

[System.Serializable]
public class StatModifier
{
    public float value;
    public object source;
    public StatModifierType type;

    public StatModifier(float value, object source, StatModifierType type = StatModifierType.Flat)
    {
        this.value = value;
        this.source = source;
        this.type = type;
    }
}

[System.Serializable]
public class CharacterStat
{
    [SerializeField] private float baseValue;
    private List<StatModifier> modifiers = new List<StatModifier>();
    private bool isDirty = true;
    private float cachedValue;

    public float Value
    {
        get
        {
            if (isDirty)
            {
                cachedValue = CalculateFinalValue();
                isDirty = false;
            }
            return cachedValue;
        }
    }

    public CharacterStat(float baseValue)
    {
        this.baseValue = baseValue;
    }

    public void AddModifier(StatModifier modifier)
    {
        modifiers.Add(modifier);
        isDirty = true;
    }

    public void RemoveModifierFromSource(object source)
    {
        int removed = modifiers.RemoveAll(mod => mod.source == source);
        if (removed > 0) isDirty = true;
    }

    private float CalculateFinalValue()
    {
        float flatSum = baseValue;
        float multProduct = 1f;

        foreach (var mod in modifiers)
        {
            if (mod.type == StatModifierType.PercentMult)
            {
                multProduct *= mod.value;
            }
            else
            {
                flatSum += mod.value;
            }
        }

        return Mathf.Max(0f, flatSum) * Mathf.Max(0f, multProduct);
    }

}