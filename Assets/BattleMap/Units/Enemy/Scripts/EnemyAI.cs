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

        int distance = GetHexDistance(enemyUnit.gridPosition, targetPlayer.gridPosition);

        if (distance > 1)
        {
            yield return StartCoroutine(TryMoveTowards(enemyUnit, targetPlayer.gridPosition));
            distance = GetHexDistance(enemyUnit.gridPosition, targetPlayer.gridPosition);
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
                    if (ab != null && ab.range >= distance && enemyUnit.runtimeStats.currentAp >= ab.apCost)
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

    private IEnumerator TryMoveTowards(Unit enemyUnit, Vector2Int targetCoords)
    {
        Dictionary<Vector2Int, int> costMap;
        var cameFrom = enemyUnit.GetReachableCellsWithPath(out costMap);

        Vector2Int bestCell = enemyUnit.gridPosition;
        int minDistToPlayer = GetHexDistance(enemyUnit.gridPosition, targetCoords);

        foreach (Vector2Int reachableCell in costMap.Keys)
        {
            if (reachableCell == targetCoords) continue;

            int dist = GetHexDistance(reachableCell, targetCoords);
            if (dist < minDistToPlayer)
            {
                minDistToPlayer = dist;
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

    private AbilityData FindAbilityByName(Unit unit, string partialName)
    {
        if (unit.blueprint == null || unit.blueprint.classData == null) return null;

        foreach (var ability in unit.blueprint.classData.classAbilities)
        {
            if (ability != null && (ability.abilityName.Contains(partialName) || ability.name.Contains(partialName)))
            {
                return ability;
            }
        }
        return null;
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
