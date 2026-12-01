using UnityEngine;

[CreateAssetMenu(fileName = "Ability_Pray", menuName = "Tactical/Abilities/PrayAbility")]
public class PrayAbility : AbilityData
{
    private void Reset()
    {
        abilityName = "Помолиться";
        apCost = 3;
        range = 0;
        valueMultiplier = 0.15f;
    }

    public override void Execute(Unit user, Unit target)
    {
        if (user == null) return;
        BattleAudioManager.Instance?.PlayHealSound();
        SpawnVfx(vfxPrefab, user.transform.position);
        Debug.Log($"{user.blueprint.unitName} возносит молитву!");
        int maxHp = Mathf.RoundToInt(user.runtimeStats.MaxHP.Value);
        int healAmount = Mathf.Max(1, Mathf.RoundToInt(maxHp * valueMultiplier));
        user.Heal(healAmount);
    }
}
