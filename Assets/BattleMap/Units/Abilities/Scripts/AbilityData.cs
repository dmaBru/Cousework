using System.Collections.Generic;
using UnityEngine;

public abstract class AbilityData : ScriptableObject
{
    [Header("Настройки способности")]
    public string abilityName;
    public int apCost = 4;
    public int range = 1;
    public float valueMultiplier = 1.0f;

    public virtual bool targetsGround => false;
    public virtual bool targetsCorpse => false;

    public abstract void Execute(Unit user, Unit target);

    public virtual void ExecuteOnCell(Unit user, Vector2Int targetCell, MapGenerator mapGenerator)
    {
        if (TurnManager.Instance != null)
        {
            Unit u = TurnManager.Instance.GetUnitAtCell(targetCell);
            if (u != null) Execute(user, u);
        }
    }

    public void ExecuteOnArea(Unit user, Vector2Int centerCoords, MapGenerator mapGenerator)
    {
        Debug.Log($"{user.blueprint.unitName} производит стрельбу градом стрел по области вокруг {centerCoords}!");
        Vector2Int[] areaOffsets = new Vector2Int[]
        {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(1, -1),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, 1)
        };
        HashSet<Unit> hitUnits = new HashSet<Unit>();
        foreach (var offset in areaOffsets)
        {
            Vector2Int hexCoord = centerCoords + offset;
            if (TurnManager.Instance != null)
            {
                Unit unit = TurnManager.Instance.GetUnitAtCell(hexCoord);
                if (unit != null && !unit.isDead && !hitUnits.Contains(unit))
                {
                    hitUnits.Add(unit);
                    float rawDamage = Random.Range(user.runtimeStats.MinDamage.Value, user.runtimeStats.MaxDamage.Value + 1) * valueMultiplier;
                    Debug.Log($"Град стрел накрыл {unit.blueprint.unitName} на клетке {hexCoord}! Урон: {rawDamage:F1}");
                    unit.TakeDamage(rawDamage, pierceArmor: false);
                }
            }
        }
    }
}
