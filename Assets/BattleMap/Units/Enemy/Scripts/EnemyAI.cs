using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class EnemyAI : MonoBehaviour
{
    public static EnemyAI Instance { get; private set; }

    [Header("Ссылки")]
    public MapGenerator mapGenerator;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public IEnumerator ExecuteEnemyTurn(Unit enemyUnit, System.Action onTurnComplete)
    {
        Debug.Log($"--- Ход ИИ: {enemyUnit.blueprint.unitName} ---");

        Unit targetPlayer = FindNearestPlayerUnit(enemyUnit);

        if (targetPlayer == null)
        {
            Debug.Log("ИИ не нашел живых целей игрока!");
            onTurnComplete?.Invoke();
            yield break;
        }

        yield return new WaitForSeconds(0.5f);

        bool canAttackFromHere = CanUnitAttackTarget(enemyUnit, targetPlayer);

        if (!canAttackFromHere)
        {
            yield return StartCoroutine(TryMoveTowardsAttackPosition(enemyUnit, targetPlayer));
        }

        if (enemyUnit.blueprint != null && enemyUnit.blueprint.classData != null)
        {
            var abilities = enemyUnit.blueprint.classData.classAbilities;
            AbilityData chosenAbility = null;

            foreach (var ab in abilities)
            {
                if (ab != null && ab.range == 0 && enemyUnit.runtimeStats.currentAp >= ab.apCost)
                {
                    if (enemyUnit.runtimeStats.currentHp < enemyUnit.runtimeStats.MaxHP.Value * 0.75f)
                    {
                        chosenAbility = ab;
                        break;
                    }
                }
            }

            if (chosenAbility == null)
            {
                List<AbilityData> attackAbilities = new List<AbilityData>();
                foreach (var ab in abilities)
                {
                    if (ab != null && CanAttackTarget(enemyUnit, targetPlayer, ab))
                    {
                        attackAbilities.Add(ab);
                    }
                }
                if (attackAbilities.Count > 0)
                {
                    chosenAbility = attackAbilities[Random.Range(0, attackAbilities.Count)];
                }
            }

            if (chosenAbility != null)
            {
                Debug.Log($"ИИ {enemyUnit.blueprint.unitName} применяет способность: {chosenAbility.abilityName}!");
                if (chosenAbility.range == 0)
                {
                    enemyUnit.UseAbilityOnTarget(enemyUnit, chosenAbility);
                }
                else if (chosenAbility.targetsGround)
                {
                    chosenAbility.ExecuteOnCell(enemyUnit, targetPlayer.gridPosition, mapGenerator);
                    enemyUnit.runtimeStats.currentAp -= chosenAbility.apCost;
                }
                else
                {
                    enemyUnit.UseAbilityOnTarget(targetPlayer, chosenAbility);
                }
                yield return new WaitForSeconds(0.6f);
            }
        }


        yield return new WaitForSeconds(0.3f);
        Debug.Log($"--- ИИ закончил ход ---");

        onTurnComplete?.Invoke();
    }

    public bool CanAttackTarget(Unit attacker, Unit target, AbilityData ability)
    {
        if (ability == null || attacker == null || target == null || target.isDead) return false;
        if (attacker.runtimeStats.currentAp < ability.apCost) return false;
        int dist = GetHexDistance(attacker.gridPosition, target.gridPosition);
        if (dist > ability.range) return false;
        if (ability.range <= 1 && mapGenerator != null)
        {
            int h1 = mapGenerator.GetCell(attacker.gridPosition).heightLevel;
            int h2 = mapGenerator.GetCell(target.gridPosition).heightLevel;
            if (Mathf.Abs(h1 - h2) > 1) return false;
        }
        return true;
    }

    private bool CanUnitAttackTarget(Unit attacker, Unit target)
    {
        if (attacker.blueprint == null || attacker.blueprint.classData == null) return false;
        foreach (var ab in attacker.blueprint.classData.classAbilities)
        {
            if (ab != null && ab.range > 0 && CanAttackTarget(attacker, target, ab))
            {
                return true;
            }
        }
        return false;
    }

    private IEnumerator TryMoveTowardsAttackPosition(Unit enemyUnit, Unit targetPlayer)
    {
        Dictionary<Vector2Int, int> costMap;
        var cameFrom = enemyUnit.GetReachableCellsWithPath(out costMap);
        Vector2Int targetCoords = targetPlayer.gridPosition;
        int targetHeight = mapGenerator.GetCell(targetCoords).heightLevel;
        Vector2Int bestCell = enemyUnit.gridPosition;
        float bestScore = float.MaxValue;
        // Ищем клетку, которая позволяет атаковать цель или приближает к допустимой высоте
        foreach (Vector2Int reachableCell in costMap.Keys)
        {
            if (reachableCell == targetCoords) continue;
            int dist = GetHexDistance(reachableCell, targetCoords);
            int hCell = mapGenerator.GetCell(reachableCell).heightLevel;
            int heightDiff = Mathf.Abs(hCell - targetHeight);
            // Если клетка в упор (дистанция 1), но высота > 1 — штрафуем ее, так как оттуда нельзя ударить в ближнем бою
            float penalty = (dist <= 1 && heightDiff > 1) ? 10f : 0f;
            float score = dist + heightDiff * 2f + penalty;
            if (score < bestScore)
            {
                bestScore = score;
                bestCell = reachableCell;
            }
        }
        if (bestCell != enemyUnit.gridPosition)
        {
            List<Vector2Int> path = enemyUnit.BuildPathToTarget(bestCell, cameFrom);
            enemyUnit.MoveTo(path);
            while (enemyUnit.gridPosition != bestCell)
            {
                yield return null;
            }
            yield return new WaitForSeconds(0.2f);
        }
    }

    private Unit FindNearestPlayerUnit(Unit enemyUnit)
    {
        Unit nearest = null;
        int minDistance = int.MaxValue;

        Unit[] allUnits = FindObjectsByType<Unit>(FindObjectsSortMode.None);
        foreach (Unit unit in allUnits)
        {
            if (unit.team == UnitTeam.Player && !unit.isDead)
            {
                int dist = GetHexDistance(enemyUnit.gridPosition, unit.gridPosition);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    nearest = unit;
                }
            }
        }
        return nearest;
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
