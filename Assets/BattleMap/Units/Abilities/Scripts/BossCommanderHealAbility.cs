using UnityEngine;

[CreateAssetMenu(fileName = "Ability_BossCommanderHeal", menuName = "Tactical/Abilities/BossCommanderHealAbility")]
public class BossCommanderHealAbility : AbilityData
{
    [Header("Параметры исцеления командира")]
    public int healRadius = 2;
    public int minHeal = 2;
    public int maxHeal = 6;
    public bool healSelf = true;

    private void Reset()
    {
        abilityName = "Командное исцеление";
        apCost = 4;
        range = 0;
        valueMultiplier = 1.0f;
        healRadius = 2;
        minHeal = 2;
        maxHeal = 6;
        healSelf = true;
    }

    public override void Execute(Unit user, Unit target)
    {
        BattleAudioManager.Instance?.PlayHealSound();
        Debug.Log($"<color=yellow>[Босс]</color> {user.blueprint.unitName} использует {abilityName} и вдохновляет союзников в радиусе {healRadius}!");

        Unit[] allUnits = Object.FindObjectsByType<Unit>(FindObjectsSortMode.None);
        int healedCount = 0;

        foreach (Unit u in allUnits)
        {
            if (u == null || u.isDead) continue;
            if (u.team != user.team) continue;
            if (!healSelf && u == user) continue;

            int dist = GetHexDistance(user.gridPosition, u.gridPosition);
            if (dist <= healRadius)
            {
                int healAmount = Random.Range(minHeal, maxHeal + 1);
                u.Heal(healAmount);
                SpawnVfx(vfxPrefab, u.transform.position);
                healedCount++;
                Debug.Log($"[Босс] Исцелен союзник {u.blueprint.unitName} на {healAmount} HP (дистанция {dist})");
            }
        }

        if (healedCount == 0)
        {
            Debug.Log($"[Босс] В радиусе {healRadius} нет союзников для исцеления.");
        }
    }

    private int GetHexDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Max(
            Mathf.Abs(a.x - b.x),
            Mathf.Abs(a.y - b.y),
            Mathf.Abs((a.x + a.y) - (b.x + b.y))
        );
    }
}
