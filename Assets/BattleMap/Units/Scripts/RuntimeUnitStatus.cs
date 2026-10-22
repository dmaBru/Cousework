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
}