using UnityEngine;

[CreateAssetMenu(fileName = "Ability_WideSlash", menuName = "Tactical/Abilities/WideSlashAbility")]
public class WideSlashAbility : AbilityData
{
    private void Reset()
    {
        abilityName = "Удар с размаха";
        apCost = 4;
        range = 1;
        valueMultiplier = 1.3f;
    }

    public override void Execute(Unit user, Unit target)
    {
        Debug.Log($"{user.blueprint.unitName} выполняет {abilityName} по {target.blueprint.unitName}!");
        int hitChance = Mathf.Clamp((int)(user.runtimeStats.Accuracy.Value - target.runtimeStats.Evasion.Value), 10, 95);
        int roll = Random.Range(0, 100);
        if (roll > hitChance)
        {
            target.ShowMiss(user);
            Debug.Log($"Промах при использовании {abilityName}! (Шанс: {hitChance}%, Выпало: {roll})");
            return;
        }
        float rawDamage = Random.Range(user.runtimeStats.MinDamage.Value, user.runtimeStats.MaxDamage.Value + 1) * valueMultiplier;
        target.TakeDamage(rawDamage);
    }

}
