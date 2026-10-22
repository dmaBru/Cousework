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

        if (distance <= 1)
        {
            AbilityData lungeAbility = FindAbilityByName(enemyUnit, "Lunge");
            AbilityData shieldWallAbility = FindAbilityByName(enemyUnit, "ShieldWall");

            List<AbilityData> validAbilities = new List<AbilityData>();

            if (lungeAbility != null && enemyUnit.runtimeStats.currentAp >= lungeAbility.apCost)
            {
                validAbilities.Add(lungeAbility);
                validAbilities.Add(lungeAbility);
            }

            if (shieldWallAbility != null && enemyUnit.runtimeStats.currentAp >= shieldWallAbility.apCost)
            {
                validAbilities.Add(shieldWallAbility);
            }

            if (validAbilities.Count > 0)
            {
                AbilityData chosenAbility = validAbilities[Random.Range(0, validAbilities.Count)];

                if (chosenAbility == lungeAbility)
                {
                    Debug.Log($"ИИ {enemyUnit.blueprint.unitName} использует Удар выпадом!");
                    enemyUnit.UseAbilityOnTarget(targetPlayer, lungeAbility);
                }
                else if (chosenAbility == shieldWallAbility)
                {
                    Debug.Log($"ИИ {enemyUnit.blueprint.unitName} использует Стену щитов!");
                    enemyUnit.UseAbilityOnTarget(enemyUnit, shieldWallAbility);
                }

                yield return new WaitForSeconds(0.6f);
            }
            else
            {
                Debug.Log($"У ИИ {enemyUnit.blueprint.unitName} недостаточно AP для способностей.");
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
