using UnityEngine;

public abstract class AbilityData : ScriptableObject
{
    [Header("Настройки способности")]
    public string abilityName;
    public int apCost = 4;
    public int range = 1;
    public float valueMultiplier = 1.0f;

    public abstract void Execute(Unit user, Unit target);
}
