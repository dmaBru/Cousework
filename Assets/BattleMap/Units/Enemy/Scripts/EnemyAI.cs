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

        // Определяем, является ли юнит дистанционным (лучником) и его максимальную дальность
        int maxAttackRange = 1;
        bool isRanged = false;
        if (enemyUnit.blueprint != null && enemyUnit.blueprint.classData != null)
        {
            foreach (var ab in enemyUnit.blueprint.classData.classAbilities)
            {
                if (ab != null && ab.range > 1)
                {
                    isRanged = true;
                    maxAttackRange = Mathf.Max(maxAttackRange, ab.range);
                }
            }
        }

        int currentDist = GetHexDistance(enemyUnit.gridPosition, targetPlayer.gridPosition);
        bool canAttackFromHere = CanUnitAttackTarget(enemyUnit, targetPlayer);

        // Лучник должен переместиться, если он не достает ДО цели, ИЛИ если враг подошел вплотную (дистанция <= 1)
        bool shouldReposition = !canAttackFromHere || (isRanged && currentDist <= 1);

        if (shouldReposition)
        {
            yield return StartCoroutine(TryMoveTowardsAttackPosition(enemyUnit, targetPlayer, isRanged, maxAttackRange));
        }

        if (enemyUnit == null || enemyUnit.isDead || (TurnManager.Instance != null && TurnManager.Instance.isBattleOver))
        {
            onTurnComplete?.Invoke();
            yield break;
        }

        // Выбор и применение способности после движения
        if (enemyUnit.blueprint != null && enemyUnit.blueprint.classData != null)
        {
            var abilities = enemyUnit.blueprint.classData.classAbilities;
            AbilityData chosenAbility = null;
            Vector2Int targetCastCell = targetPlayer.gridPosition;

            // 0. Способность Босса: Командное исцеление (если есть раненые союзники в радиусе 2)
            BossCommanderHealAbility bossHeal = null;
            foreach (var ab in abilities)
            {
                if (ab is BossCommanderHealAbility bha)
                {
                    bossHeal = bha;
                    break;
                }
            }

            bool inAttackRange = CanUnitAttackTarget(enemyUnit, targetPlayer);

            if (bossHeal != null && enemyUnit.runtimeStats.currentAp >= bossHeal.apCost)
            {
                int woundedCount = CountWoundedAlliesInRadius(enemyUnit, bossHeal.healRadius);
                if (woundedCount > 0)
                {
                    if (inAttackRange)
                    {
                        // Шанс применения примерно четверть (~25%) по сравнению с боевыми навыками
                        if (Random.value < 0.25f)
                        {
                            chosenAbility = bossHeal;
                            Debug.Log($"[EnemyAI] Босс решил применить {bossHeal.abilityName} (шанс 25%, раненых союзников в радиусе: {woundedCount})");
                        }
                    }
                    else
                    {
                        // Если атаковать никого не может, но союзники рядом ранены — лечит их
                        chosenAbility = bossHeal;
                        Debug.Log($"[EnemyAI] Босс вне радиуса атаки и применяет {bossHeal.abilityName} для {woundedCount} союзников");
                    }
                }
            }

            // 1. Самоисцеление/бафф, если здоровье < 50% и способность не босс-хил
            if (chosenAbility == null)
            {
                foreach (var ab in abilities)
                {
                    if (ab != null && ab.range == 0 && ab != bossHeal && enemyUnit.runtimeStats.currentAp >= ab.apCost)
                    {
                        if (enemyUnit.runtimeStats.currentHp < enemyUnit.runtimeStats.MaxHP.Value * 0.5f)
                        {
                            chosenAbility = ab;
                            break;
                        }
                    }
                }
            }

            // 2. Если бафф не нужен, ищем атакующую способность
            if (chosenAbility == null)
            {
                // Сначала проверяем стрельбу по области (targetsGround)
                AbilityData areaAbility = null;
                foreach (var ab in abilities)
                {
                    if (ab != null && ab.targetsGround && CanAttackTarget(enemyUnit, targetPlayer, ab))
                    {
                        areaAbility = ab;
                        break;
                    }
                }

                if (areaAbility != null)
                {
                    // Проверяем: нет ли в зоне поражения СОЮЗНИКОВ для ИИ юнита
                    bool hasAlliesInArea = CheckIfAlliesInArea(targetPlayer.gridPosition, enemyUnit.team);
                    if (!hasAlliesInArea)
                    {
                        chosenAbility = areaAbility;
                        targetCastCell = targetPlayer.gridPosition;
                        Debug.Log($"[EnemyAI] {enemyUnit.blueprint.unitName} использует {areaAbility.abilityName}: союзников в области нет!");
                    }
                    else
                    {
                        Debug.Log($"[EnemyAI] {enemyUnit.blueprint.unitName} не использует {areaAbility.abilityName}: в зоне поражения есть союзники!");
                    }
                }

                // Если стрельба по области не подошла или её нет — используем точечную атаку
                if (chosenAbility == null)
                {
                    List<AbilityData> attackAbilities = new List<AbilityData>();
                    foreach (var ab in abilities)
                    {
                        if (ab != null && !ab.targetsGround && ab.range > 0 && CanAttackTarget(enemyUnit, targetPlayer, ab))
                        {
                            attackAbilities.Add(ab);
                        }
                    }
                    if (attackAbilities.Count > 0)
                    {
                        // Приоритет способности с наибольшим уроном/дальностью
                        attackAbilities.Sort((a, b) => (b.valueMultiplier * b.range).CompareTo(a.valueMultiplier * a.range));
                        chosenAbility = attackAbilities[0];
                    }
                }
            }

            // Применяем выбранную способность
            if (chosenAbility != null)
            {
                Debug.Log($"ИИ {enemyUnit.blueprint.unitName} применяет способность: {chosenAbility.abilityName}!");
                if (chosenAbility.range == 0)
                {
                    yield return StartCoroutine(enemyUnit.ExecuteAbilityOnTargetRoutine(enemyUnit, chosenAbility));
                }
                else if (chosenAbility.targetsGround)
                {
                    yield return StartCoroutine(enemyUnit.ExecuteAbilityOnCellRoutine(targetCastCell, mapGenerator, chosenAbility));
                }
                else
                {
                    yield return StartCoroutine(enemyUnit.ExecuteAbilityOnTargetRoutine(targetPlayer, chosenAbility));
                }
                yield return new WaitForSeconds(0.4f);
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

    private bool CheckIfAlliesInArea(Vector2Int centerCoords, UnitTeam attackerTeam)
    {
        Vector2Int[] areaOffsets = new Vector2Int[]
        {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(1, -1),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, 1)
        };

        foreach (var offset in areaOffsets)
        {
            Vector2Int hexCoord = centerCoords + offset;
            if (TurnManager.Instance != null)
            {
                Unit unit = TurnManager.Instance.GetUnitAtCell(hexCoord);
                if (unit != null && !unit.isDead && unit.team == attackerTeam)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private IEnumerator TryMoveTowardsAttackPosition(Unit enemyUnit, Unit targetPlayer, bool isRanged, int maxAttackRange)
    {
        Dictionary<Vector2Int, int> costMap;
        var cameFrom = enemyUnit.GetReachableCellsWithPath(out costMap);
        Vector2Int targetCoords = targetPlayer.gridPosition;
        int targetHeight = mapGenerator.GetCell(targetCoords).heightLevel;
        Vector2Int bestCell = enemyUnit.gridPosition;
        float bestScore = float.MaxValue;

        foreach (Vector2Int reachableCell in costMap.Keys)
        {
            if (reachableCell == targetCoords) continue;
            int dist = GetHexDistance(reachableCell, targetCoords);
            int hCell = mapGenerator.GetCell(reachableCell).heightLevel;
            int heightDiff = Mathf.Abs(hCell - targetHeight);

            float score;
            if (isRanged)
            {
                // Лучник держит дистанцию от 2 до maxAttackRange:
                if (dist <= 1)
                {
                    // Огромный штраф за стояние в упор
                    score = 200f + dist;
                }
                else if (dist <= maxAttackRange)
                {
                    // В пределах дальности выстрела! Предпочитает держаться как можно дальше (ближе к maxAttackRange)
                    score = (maxAttackRange - dist) * 2f + heightDiff * 2f;
                }
                else
                {
                    // Слишком далеко, нужно подходить ближе
                    score = 50f + (dist - maxAttackRange) * 10f + heightDiff * 2f;
                }
            }
            else
            {
                // Мили-юнит подходит в упор
                float penalty = (dist <= 1 && heightDiff > 1) ? 20f : 0f;
                score = dist + heightDiff * 2f + penalty;
            }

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
            while (enemyUnit != null && !enemyUnit.isDead && enemyUnit.isMoving)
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

    private int CountWoundedAlliesInRadius(Unit caster, int radius)
    {
        int count = 0;
        Unit[] allUnits = FindObjectsByType<Unit>(FindObjectsSortMode.None);
        foreach (Unit u in allUnits)
        {
            if (u != null && !u.isDead && u.team == caster.team && u != caster)
            {
                if (u.runtimeStats.currentHp < u.runtimeStats.MaxHP.Value)
                {
                    if (GetHexDistance(caster.gridPosition, u.gridPosition) <= radius)
                    {
                        count++;
                    }
                }
            }
        }
        return count;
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
