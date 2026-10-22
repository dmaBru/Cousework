using UnityEngine;

public enum UnitRace { Human, Goblin, Undead };

[CreateAssetMenu(fileName = "Race_", menuName = "Tactical/Data/Race Data")]
public class RaceData : ScriptableObject
{
    public UnitRace raceType;
    public string raceName;
    [Header("Расовые модификаторы")]
    public int hpBonus = 0;
    public int initiativeBonus = 0;
}
