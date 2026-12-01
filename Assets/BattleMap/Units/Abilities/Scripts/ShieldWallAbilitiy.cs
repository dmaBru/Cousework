using UnityEngine;

[CreateAssetMenu(fileName = "Ability_ShieldWall", menuName = "Tactical/Abilities/Shield Wall")]

public class ShieldWallAbilitiy : AbilityData
{
    public override void Execute(Unit user, Unit target)
    {
        BattleAudioManager.Instance?.PlayShieldWallSound();
        Debug.Log($"{user.blueprint.unitName} использует Стена щитов!");

        float evasionBonus = valueMultiplier * 20f;
        StatModifier shieldMod = new StatModifier(evasionBonus, "ShieldWall");
        user.runtimeStats.Evasion.AddModifier(shieldMod);

        DamagePopup.CreateText(user.transform.position, $"+{Mathf.RoundToInt(evasionBonus)} УВОРОТ", new Color(0.35f, 0.75f, 1f, 1f));

        Debug.Log($"Уворот увеличен на {evasionBonus}.");
    }
}
