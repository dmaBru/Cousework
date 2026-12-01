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
            target.ShowMiss(user);
            Debug.Log($"Промах! (Выпало: {roll}, Шанс: {hitChance}%)");
            return;
        }

        float rawDamage = Random.Range(user.runtimeStats.MinDamage.Value, user.runtimeStats.MaxDamage.Value + 1) * valueMultiplier;

        target.TakeDamage(rawDamage);
        
    }
}
