using UnityEngine;

[CreateAssetMenu(fileName = "Ability_DarkMend", menuName = "Tactical/Abilities/DarkMendAbility")]
public class DarkMendAbility : AbilityData
{
    [Header("Параметры восстановления")]
    public int minHeal = 5;
    public int maxHeal = 8;

    public override bool targetsAllyOnly => true;
    public override bool isDamageAbility => false;

    private void Reset()
    {
        abilityName = "Тёмное восстановление";
        description = "Восстанавливает здоровье выбранному союзному миньону без потери HP некроманта.";
        apCost = 4;
        range = 3;
        valueMultiplier = 1.0f;
    }

    public override void Execute(Unit user, Unit target)
    {
        if (user == null || target == null || target.isDead) return;

        if (target.team != user.team || target == user)
        {
            Debug.LogWarning("[DarkMend] Можно применить только на союзного миньона!");
            user.runtimeStats.currentAp = Mathf.Min(
                user.runtimeStats.currentAp + apCost,
                Mathf.RoundToInt(user.runtimeStats.ActionPoints.Value)
            );
            return;
        }

        BattleAudioManager.Instance?.PlayHealSound();
        SpawnVfx(vfxPrefab, target.transform.position + Vector3.up * 0.85f);

        int healAmount = Random.Range(minHeal, maxHeal + 1);
        target.Heal(healAmount);
        Debug.Log($"[DarkMend] {user.blueprint.unitName} восстановил {healAmount} HP союзнику {target.blueprint.unitName}.");
    }
}
