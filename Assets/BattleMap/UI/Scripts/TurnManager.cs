using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.UI;

public enum GameTurnState
{
    PlayerTurn,
    EnemyTurn,
    Processing
}

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance { get; private set; }

    [Header("Состояние хода")]
    public GameTurnState currentState = GameTurnState.PlayerTurn;
    public int currentTurnNumber = 1;

    [Header("Список юнитов на арене")]
    public List<Unit> allUnits = new List<Unit>();

    [Header("UI элементы")]
    public Button endTurnButton;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        StartCoroutine(InitTurnRoutine());
    }

    private IEnumerator InitTurnRoutine()
    {
        yield return new WaitForEndOfFrame();
        FindAllUnitsOnScene();
        StartPlayerTurn();
    }

    public void FindAllUnitsOnScene()
    {
        allUnits.Clear();
        Unit[] foundUnits = FindObjectsByType<Unit>(FindObjectsSortMode.None);
        allUnits.AddRange(foundUnits);
    }

    public void EndPlayerTurn()
    {
        if (currentState != GameTurnState.PlayerTurn)
        {
            return;
        }

        StartCoroutine(EnemyTurnRoutine());
    }

    private void StartPlayerTurn()
    {
        currentState = GameTurnState.PlayerTurn;

        if (endTurnButton != null)
        {
            endTurnButton.interactable = true;
        }

        Debug.Log($"--- НАЧАЛО ХОДА ИГРОКА№ {currentTurnNumber} ---");

        foreach (var unit in allUnits)
        {
            if (unit != null && unit.team == UnitTeam.Player)
            {
                unit.StartTurn();
            }
        }
    }

    public Unit SpawnEnemyUnit(UnitBlueprint enemyBlueprint, MapGenerator mapGenerator)
    {
        List<Vector2Int> allCoords = new List<Vector2Int>(mapGenerator.AllGridCells.Keys);
        Vector2Int randomCoords = Vector2Int.zero;
        bool foundValidCell = false;

        for (int i = 0; i < 100; i++)
        {
            Vector2Int candidate = allCoords[Random.Range(0, allCoords.Count)];
            var cell = mapGenerator.GetCell(candidate);

            if (cell.isWalkable && candidate.x > mapGenerator.playerSpawnWidth + 3)
            {
                randomCoords = candidate;
                foundValidCell = true;
                break;
            }
        }

        if (!foundValidCell) return null;

        GameObject enemyObj = new GameObject($"Enemy_{enemyBlueprint.unitName}");
        Unit enemyUnit = enemyObj.AddComponent<Unit>();

        enemyUnit.team = UnitTeam.Enemy;
        enemyUnit.Initialize(enemyBlueprint, randomCoords, mapGenerator);

        if (!allUnits.Contains(enemyUnit))
        {
            allUnits.Add(enemyUnit);
        }

        return enemyUnit;
    }

    private IEnumerator EnemyTurnRoutine()
    {
        currentState = GameTurnState.EnemyTurn;

        if (endTurnButton != null)
        {
            endTurnButton.interactable = false;
        }

        Debug.Log("=== ХОД ПРОТИВНИКА (ИИ думает...) ===");

        yield return new WaitForSeconds(0.5f);

        // 1. Находим всех живых врагов на сцене
        List<Unit> enemies = new List<Unit>();
        foreach (Unit unit in allUnits) // Предполагается, что allUnits — это список всех юнитов на сцене
        {
            if (unit != null && unit.team == UnitTeam.Enemy && !unit.isDead)
            {
                enemies.Add(unit);
            }
        }

        // 2. Если врагов нет, сразу возвращаем ход игроку
        if (enemies.Count == 0)
        {
            Debug.Log("На поле нет живых врагов!");
        }
        else
        {
            // 3. Запускаем ход для каждого врага по очереди
            foreach (var enemy in enemies)
            {
                if (enemy.isDead) continue;

                enemy.StartTurn();

                bool isEnemyTurnFinished = false;

                // Запускаем ИИ для текущего врага и ждем, пока он закончит
                if (EnemyAI.Instance != null)
                {
                    yield return StartCoroutine(EnemyAI.Instance.ExecuteEnemyTurn(enemy, () => {
                        isEnemyTurnFinished = true;
                    }));
                }
                else
                {
                    // На случай, если компонент EnemyAI забыли повесить на сцену
                    isEnemyTurnFinished = true;
                }

                // Небольшая пауза между ходами разных врагов
                yield return new WaitForSeconds(0.3f);
            }
        }

        // 4. Когда все враги походили, переходим к новому раунду игрока
        currentTurnNumber++;
        StartPlayerTurn();
    }
}