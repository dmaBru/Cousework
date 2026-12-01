using UnityEngine;

[CreateAssetMenu(fileName = "Ability_AimedShot", menuName = "Tactical/Abilities/AimedShotAbility")]
public class AimedShotAbility : AbilityData
{
    [Header("Бонус к шансу попадания")]
    public int accuracyBonus = 20;

    private void Reset()
    {
        abilityName = "Прицельный выстрел";
        apCost = 4;
        range = 4;
        valueMultiplier = 1.4f;
    }

    public override void Execute(Unit user, Unit target)
    {
        Debug.Log($"{user.blueprint.unitName} совершает Прицельный выстрел в {target.blueprint.unitName}!");
        int hitChance = Mathf.Clamp((int)(user.runtimeStats.Accuracy.Value + accuracyBonus - target.runtimeStats.Evasion.Value), 10, 99);
        int roll = Random.Range(0, 100);
        if (roll > hitChance)
        {
            target.ShowMiss(user);
            Debug.Log($"Промах при прицельном выстреле! (Шанс: {hitChance}%, Выпало: {roll})");
            return;
        }
        float rawDamage = Random.Range(user.runtimeStats.MinDamage.Value, user.runtimeStats.MaxDamage.Value + 1) * valueMultiplier;
        target.TakeDamage(rawDamage);
    }
}
