using UnityEngine;

public class RuntimeUnitStatus
{
    public CharacterStat MaxHP;
    public CharacterStat Armor;
    public CharacterStat ActionPoints;
    public CharacterStat Initiative;
    public CharacterStat MinDamage;
    public CharacterStat MaxDamage;
    public CharacterStat Accuracy;
    public CharacterStat Evasion;

    public int currentHp;
    public int currentAp;
    public int currentArmor;

    public RuntimeUnitStatus(int maxHp, int armor, int actionPoints, int initiative, int minDamage, int maxDamage, int accuracy, int evasion)
    {
        MaxHP = new CharacterStat(maxHp);
        Armor = new CharacterStat(armor);
        ActionPoints = new CharacterStat(actionPoints);
        Initiative = new CharacterStat(initiative);
        MinDamage = new CharacterStat(minDamage);
        MaxDamage = new CharacterStat(maxDamage);
        Accuracy = new CharacterStat(accuracy);
        Evasion = new CharacterStat(evasion);

        currentHp = maxHp;
        currentAp = actionPoints;
        currentArmor = armor;
    }

    public CharacterStat GetStat(StatSystem statType)
    {
        switch (statType)
        {
            case StatSystem.MaxHP: return MaxHP;
            case StatSystem.Armor: return Armor;
            case StatSystem.ActionPoints: return ActionPoints;
            case StatSystem.Initiative: return Initiative;
            case StatSystem.MinDamage: return MinDamage;
            case StatSystem.MaxDamage: return MaxDamage;
            case StatSystem.Accuracy: return Accuracy;
            case StatSystem.Evasion: return Evasion;
            default: return null;
        }
    }

    /// <summary>
    /// Пересчитывает текущие пулы здоровья, брони и ОД после наложения постоянных модификаторов (например, артефактов).
    /// </summary>
    public void RefreshCurrentPoolsFromStats()
    {
        currentHp = Mathf.Max(1, Mathf.RoundToInt(MaxHP.Value));
        currentArmor = Mathf.Max(0, Mathf.RoundToInt(Armor.Value));
        currentAp = Mathf.Max(1, Mathf.RoundToInt(ActionPoints.Value));
    }
}