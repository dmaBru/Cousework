using UnityEngine;

[CreateAssetMenu(fileName = "Ability_WeaknessCurse", menuName = "Tactical/Abilities/WeaknessCurseAbility")]
public class WeaknessCurseAbility : AbilityData
{
    [Header("Параметры проклятия слабости")]
    public int durationTurns = 3;
    public int damageReduction = 3;
    public int armorReduction = 2;

    public override bool targetsEnemyOnly => true;
    public override bool isDamageAbility => false;

    private void Reset()
    {
        abilityName = "Проклятие слабости";
        description = "Проклинает врага на 3 хода: снижает его урон на 3 и броню на 2.";
        apCost = 6;
        range = 3;
        valueMultiplier = 1.0f;
    }

    public override void Execute(Unit user, Unit target)
    {
        if (user == null || target == null || target.isDead) return;

        if (target.team == user.team)
        {
            Debug.LogWarning("[WeaknessCurse] Можно применять только на врага!");
            user.runtimeStats.currentAp = Mathf.Min(
                user.runtimeStats.currentAp + apCost,
                Mathf.RoundToInt(user.runtimeStats.ActionPoints.Value)
            );
            return;
        }

        BattleAudioManager.Instance?.PlayExhaustionMagicSound();
        SpawnVfx(vfxPrefab, target.transform.position + Vector3.up * 0.9f);

        target.ApplyTimedWeaknessCurse(damageReduction, armorReduction, durationTurns);
        DamagePopup.CreateText(target.transform.position + Vector3.up * 0.25f, "СЛАБОСТЬ!", new Color(0.8f, 0.45f, 1f, 1f), 5.2f);
        Debug.Log($"[WeaknessCurse] {user.blueprint.unitName} проклинает {target.blueprint.unitName}: -{damageReduction} урона, -{armorReduction} брони на {durationTurns} хода.");
    }
}
