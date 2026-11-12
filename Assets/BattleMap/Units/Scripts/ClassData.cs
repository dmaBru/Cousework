using System.Collections.Generic;
using UnityEngine;

public enum UnitClass { Spearman, Swordsman, Archer, Necromancer };

[CreateAssetMenu(fileName = "Class_", menuName = "Tactical/Data/Class Data")]
public class ClassData : ScriptableObject
{
    public UnitClass classType;
    public string className;

    [Header("Базовые статы класса")]
    public int baseHp = 50;
    public int baseArmor = 10;
    public int baseAP = 10;
    public int baseInitiative = 12;
    public int baseMinDamage = 2;
    public int baseMaxDamage = 6;
    public int baseAccuracy = 80;
    public int baseEvasion = 20;

    [Header("Доступные способности")]
    public List<AbilityData> classAbilities = new List<AbilityData>();
}
