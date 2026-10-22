using UnityEngine;

[CreateAssetMenu(fileName = "Ability_Lunge", menuName = "Tactical/Abilities/Lunge Attack")]
public class LungeAbility : AbilityData
{
    public override void Execute(Unit user, Unit target)
    {
        Debug.Log($"{user.blueprint.unitName} использует Удар выпадом по {target.blueprint.unitName}!");

        int hitChance = Mathf.Clamp((int)(user.runtimeStats.Accuracy.Value - target.runtimeStats.Evasion.Value), 10, 95);
        int roll = Random.Range(0, 100);

        if (roll > hitChance)
        {
            Debug.Log($"Промах! (Выпало: {roll}, Шанс: {hitChance}%)");
            return;
        }

        float rawDamage = Random.Range(user.runtimeStats.MinDamage.Value, user.runtimeStats.MaxDamage.Value + 1) * valueMultiplier;

        int currentArmor = target.runtimeStats.currentArmor;

        if (currentArmor > 0)
        {
            // Если броня есть — наносим урон по броне и 25% урона по HP
            target.runtimeStats.currentArmor = Mathf.Max(0, currentArmor - Mathf.RoundToInt(rawDamage));

            float hpDamage = rawDamage * 0.25f;
            target.runtimeStats.currentHp = Mathf.Max(0, target.runtimeStats.currentHp - Mathf.RoundToInt(hpDamage));

            Debug.Log($"Удар по броне: {rawDamage:F1} | Броня врага: {target.runtimeStats.currentArmor} | HP врага: {target.runtimeStats.currentHp}");
        }
        else
        {
            target.runtimeStats.currentHp = Mathf.Max(0, target.runtimeStats.currentHp - Mathf.RoundToInt(rawDamage));

            Debug.Log($"Урон: {rawDamage:F1} | Броня врага: {target.runtimeStats.currentArmor:F1} | HP врага: {target.runtimeStats.currentHp}");
        }

        if (target.runtimeStats.currentHp <= 0)
        {
            target.Die();
        }
    }
}
