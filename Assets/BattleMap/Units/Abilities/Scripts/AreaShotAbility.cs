using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Ability_AreaShot", menuName = "Tactical/Abilities/AreaShotAbility")]
public class AreaShotAbility : AbilityData
{
    public override bool targetsGround => true;

    private void Reset()
    {
        abilityName = "Стрельба по области";
        apCost = 5;
        range = 4;
        valueMultiplier = 0.6f;
    }

    public override void Execute(Unit user, Unit target)
    {
        ExecuteOnArea(user, target.gridPosition, null);
    }

    public override void ExecuteOnCell(Unit user, Vector2Int targetCell, MapGenerator mapGenerator)
    {
        ExecuteOnArea(user, targetCell, mapGenerator);
    }
}
