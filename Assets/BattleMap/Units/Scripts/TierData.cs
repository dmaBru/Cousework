using UnityEngine;

public enum UnitTier { Copper, Iron, Gold };

[CreateAssetMenu(fileName = "Tier_", menuName = "Tactical/Data/Tier Data")]
public class TierData : ScriptableObject
{
    public UnitTier tierType;
    public string tierName;
    [Header("Множитель характеристик уровня")]
    public float statMultiplier = 1.0f;
    public int armorBonus = 0;
}
