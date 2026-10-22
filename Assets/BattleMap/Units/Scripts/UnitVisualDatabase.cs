using JetBrains.Annotations;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct UnitVisualEntry
{
    public UnitRace race;
    public UnitTier tier;
    public UnitClass unitClass;
    public GameObject visualPrefab;
}

[CreateAssetMenu(fileName = "UnitVisualDatabase", menuName = "Tactical/Data/Unit Visuals")]
public class UnitVisualDatabase : ScriptableObject
{
    [Header("Префабы")]
    [SerializeField] private List<UnitVisualEntry> entries = new List<UnitVisualEntry>();

    public GameObject GetVisualPrefab(UnitRace race, UnitTier tier, UnitClass unitClass)
    {
        foreach (var entry in entries)
        {
            if (entry.race == race && entry.unitClass == unitClass && entry.tier == tier)
            {
                return entry.visualPrefab;
            }
        }
        
        return null;
    }
}
