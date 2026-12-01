using UnityEngine;

[CreateAssetMenu(fileName = "Ability_LifeDrain", menuName = "Tactical/Abilities/LifeDrainAbility")]
public class LifeDrainAbility : AbilityData
{
    [Header("Настройки высасывания")]
    [Tooltip("Доля нанесенного урона, возвращаемая в виде здоровья")]
    [Range(0f, 1f)]
    public float healFraction = 0.5f;
    [Tooltip("Префаб летящего потока жизненной силы от цели к некроманту")]
    public GameObject drainStreamPrefab;

    public override bool targetsGround => false;

    private void Reset()
    {
        abilityName = "Высасывание жизни";
        apCost = 4;
        range = 3;
        valueMultiplier = 1.0f;
        healFraction = 0.5f;
    }

    public override void Execute(Unit user, Unit target)
    {
        if (user == null || target == null || target.isDead) return;

        if (target.team == user.team)
        {
            Debug.LogWarning("[LifeDrain] Нельзя применить 'Высасывание жизни' на союзника!");
            user.runtimeStats.currentAp = Mathf.Min(
                user.runtimeStats.currentAp + apCost,
                Mathf.RoundToInt(user.runtimeStats.ActionPoints.Value)
            );
            return;
        }

        int minDmg = (int)user.runtimeStats.MinDamage.Value;
        int maxDmg = (int)user.runtimeStats.MaxDamage.Value;
        float rawDamage = Random.Range(minDmg, maxDmg + 1) * valueMultiplier;

        Debug.Log($"[LifeDrain] {user.blueprint.unitName} применяет 'Высасывание жизни' на {target.blueprint.unitName}! Урон: {rawDamage:F1}");

        BattleAudioManager.Instance?.PlayExhaustionMagicSound();
        SpawnVfx(vfxPrefab, target.transform.position + Vector3.up * 0.9f);
        AbilityStreamVfx.Launch(drainStreamPrefab, target.transform.position + Vector3.up * 0.85f, target, user, 0.42f);
        target.TakeDamage(rawDamage, pierceArmor: true, playHitSound: false);

        int userMaxHp = Mathf.RoundToInt(user.runtimeStats.MaxHP.Value);
        if (user.runtimeStats.currentHp < userMaxHp)
        {
            int healAmount = Mathf.Max(1, Mathf.RoundToInt(rawDamage * healFraction));
            user.Heal(healAmount);
            Debug.Log($"[LifeDrain] {user.blueprint.unitName} поглотил жизненную силу и восстановил {healAmount} HP!");
        }
    }
}