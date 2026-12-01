using UnityEngine;

[CreateAssetMenu(fileName = "UnitBlueprint_", menuName = "Tactical/Data/Unit Blueprint")]
public class UnitBlueprint : ScriptableObject
{
    public string unitName;
    public RaceData raceData;
    public ClassData classData;
    public TierData tierData;

    [Header("Иконка для карточки")]
    public Sprite icon;

    [Header("Особый статус")]
    public bool isBoss = false;

    public RuntimeUnitStatus CreateRuntimeStatus()
    {
        if (classData == null || tierData == null) return null;

        float mult = tierData.statMultiplier;

        int finalHp = Mathf.RoundToInt((classData.baseHp + (raceData != null ? raceData.hpBonus : 0)) * mult);
        int finalArmor = Mathf.RoundToInt(classData.baseArmor * mult) + tierData.armorBonus;
        int finalInitiative = Mathf.RoundToInt((classData.baseInitiative + (raceData != null ? raceData.initiativeBonus : 0)) * mult);
        int finalMinDmg = Mathf.RoundToInt(classData.baseMinDamage * mult);
        int finalMaxDmg = Mathf.RoundToInt(classData.baseMaxDamage * mult);

        return new RuntimeUnitStatus(
            maxHp: finalHp,
            armor: finalArmor,
            actionPoints: classData.baseAP,
            initiative: finalInitiative,
            minDamage: finalMinDmg,
            maxDamage: finalMaxDmg,
            accuracy: classData.baseAccuracy,
            evasion: classData.baseEvasion
        );
    }
}