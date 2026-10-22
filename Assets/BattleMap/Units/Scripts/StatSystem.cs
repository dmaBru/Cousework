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

[System.Serializable]
public class StatModifier
{
    public float value;
    public object source;
     public StatModifier(float value, object source)
    {
        this.value = value;
        this.source = source;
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
        float sum = baseValue;
        foreach(var mod in modifiers)
        {
            sum += mod.value;
        }
        return Mathf.Max(0, sum);
    }

}