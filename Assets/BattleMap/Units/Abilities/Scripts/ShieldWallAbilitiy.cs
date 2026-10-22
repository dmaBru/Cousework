using UnityEngine;

[CreateAssetMenu(fileName = "Ability_ShieldWall", menuName = "Tactical/Abilities/Shield Wall")]

public class ShieldWallAbilitiy : AbilityData
{
    public override void Execute(Unit user, Unit target)
    {
        Debug.Log($"{user.blueprint.unitName} использует Стена щитов!");

        float evasionBonus = valueMultiplier * 20f;
        StatModifier shieldMod = new StatModifier(evasionBonus, "ShieldWall");
        user.runtimeStats.Evasion.AddModifier(shieldMod);

        Debug.Log($"Уворот увеличен на {evasionBonus}.");
    }
}
