using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.UI;
using TMPro;

public enum GameTurnState
{
    Deployment,
    PlayerTurn,
    EnemyTurn,
    Processing
}

public class TurnManager : MonoBehaviour
{
    private static TurnManager _instance;
    public static TurnManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<TurnManager>();
            }
            return _instance;
        }
    }

    [Header("Состояние хода")]
    public GameTurnState currentState = GameTurnState.Deployment;
    public int currentTurnNumber = 1;
    public bool isBattleOver = false;
    [HideInInspector] public int soulsEarnedThisBattle = 0;

    [Header("Список юнитов на арене")]
    public List<Unit> allUnits = new List<Unit>();
    public List<Unit> deadBodies = new List<Unit>();

    [Header("UI элементы")]
    public Button endTurnButton;
    private TextMeshProUGUI endTurnButtonText;

    [Header("Ускорение времени (Space)")]
    public float fastForwardSpeed = 2.5f;
    private bool isFastForwardActive = false;
    private float spaceKeyDownTime = 0f;
    private bool isSpeedToggled = false;
    private TextMeshProUGUI speedIndicatorText;

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else if (_instance != this) Destroy(gameObject);
    }

    public static void SetInstanceForTests(TurnManager instance)
    {
        _instance = instance;
    }

    private void Start()
    {
        soulsEarnedThisBattle = 0;
        InitEndTurnButton();
        InitSpeedIndicator();
        StartCoroutine(InitTurnRoutine());
    }

    private void Update()
    {
        HandleSpeedUpInput();
    }

    private void InitSpeedIndicator()
    {
        Canvas canvas = (UnitHUDManager.Instance != null) ? UnitHUDManager.Instance.GetComponentInParent<Canvas>() : null;
        if (canvas == null)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas = c;
                    break;
                }
            }
        }
        if (canvas == null) return;

        // Находим корневую панель хода (например, TurnHeaderBackground) внутри Canvas
        Transform turnPanel = null;
        if (UnitHUDManager.Instance != null && UnitHUDManager.Instance.turnPhaseText != null)
        {
            Transform current = UnitHUDManager.Instance.turnPhaseText.transform;
            while (current.parent != null && current.parent != canvas.transform)
            {
                current = current.parent;
            }
            if (current.parent == canvas.transform)
            {
                turnPanel = current;
            }
        }

        GameObject indObj = new GameObject("SpeedIndicator", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rt = indObj.GetComponent<RectTransform>();

        if (turnPanel != null)
        {
            indObj.transform.SetParent(turnPanel, false);
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -10f);
        }
        else
        {
            indObj.transform.SetParent(canvas.transform, false);
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -185f);
        }

        rt.sizeDelta = new Vector2(420f, 38f);

        speedIndicatorText = indObj.GetComponent<TextMeshProUGUI>();
        speedIndicatorText.fontSize = 22f;
        speedIndicatorText.fontStyle = FontStyles.Bold;
        speedIndicatorText.alignment = TextAlignmentOptions.Center;
        speedIndicatorText.color = new Color(1f, 0.85f, 0.25f, 1f);
        speedIndicatorText.text = ">> УСКОРЕНИЕ (x2.5)";
        speedIndicatorText.raycastTarget = false;

        var shadow = indObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);

        indObj.SetActive(false);
    }

    private void HandleSpeedUpInput()
    {
        if (isBattleOver)
        {
            if (Time.timeScale != 1f) Time.timeScale = 1f;
            if (speedIndicatorText != null && speedIndicatorText.gameObject.activeSelf)
            {
                speedIndicatorText.gameObject.SetActive(false);
            }
            return;
        }

        // При нажатии Пробела сбрасываем фокус с UI-кнопок, чтобы Space не кликал случайно кнопки интерфейса
        if (Input.GetKeyDown(KeyCode.Space))
        {
            spaceKeyDownTime = Time.unscaledTime;
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            }
        }

        if (Input.GetKey(KeyCode.Space))
        {
            Time.timeScale = fastForwardSpeed;
            isFastForwardActive = true;
            if (speedIndicatorText != null && !speedIndicatorText.gameObject.activeSelf)
            {
                speedIndicatorText.gameObject.SetActive(true);
            }
        }
        else if (Input.GetKeyUp(KeyCode.Space))
        {
            float duration = Time.unscaledTime - spaceKeyDownTime;
            if (duration < 0.25f)
            {
                // Быстрое нажатие переключает режим (Toggle)
                isSpeedToggled = !isSpeedToggled;
            }
            else
            {
                // Длинное удержание возвращает к обычной скорости при отпускании
                isSpeedToggled = false;
            }

            Time.timeScale = isSpeedToggled ? fastForwardSpeed : 1.0f;
            isFastForwardActive = isSpeedToggled;

            if (speedIndicatorText != null)
            {
                speedIndicatorText.gameObject.SetActive(isFastForwardActive);
            }
        }
        else if (!isSpeedToggled && isFastForwardActive)
        {
            Time.timeScale = 1.0f;
            isFastForwardActive = false;
            if (speedIndicatorText != null && speedIndicatorText.gameObject.activeSelf)
            {
                speedIndicatorText.gameObject.SetActive(false);
            }
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1.0f;
        if (_instance == this) _instance = null;
    }

    private void InitEndTurnButton()
    {
        if (endTurnButton == null)
        {
            GameObject btnObj = GameObject.Find("EndTurn");
            if (btnObj != null) endTurnButton = btnObj.GetComponent<Button>();
        }
        if (endTurnButton != null)
        {
            endTurnButtonText = endTurnButton.GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    private IEnumerator InitTurnRoutine()
    {
        yield return new WaitForEndOfFrame();
        FindAllUnitsOnScene();
        StartDeploymentPhase();
    }

    public void StartDeploymentPhase()
    {
        currentState = GameTurnState.Deployment;
        if (endTurnButton != null)
        {
            endTurnButton.interactable = true;
            endTurnButton.onClick.RemoveAllListeners();
            endTurnButton.onClick.AddListener(FinishDeployment);
        }
        if (endTurnButtonText != null)
        {
            endTurnButtonText.text = "Закончить Расстановку";
        }
        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.UpdateTurnDisplay(GameTurnState.Deployment, 0);
        }
        Debug.Log("=== ФАЗА РАССТАНОВКИ: Разместите бойцов в первых 3-4 рядах ===");
    }

    public void FinishDeployment()
    {
        if (currentState != GameTurnState.Deployment) return;
        if (UnitSelectionController.Instance != null)
        {
            UnitSelectionController.Instance.DeselectCurrentUnit();
        }
        if (endTurnButton != null)
        {
            endTurnButton.onClick.RemoveAllListeners();
            endTurnButton.onClick.AddListener(EndPlayerTurn);
        }
        if (endTurnButtonText != null)
        {
            endTurnButtonText.text = "Закончить Ход";
        }
        currentTurnNumber = 1;
        StartPlayerTurn();
    }

    public void FindAllUnitsOnScene()
    {
        allUnits.Clear();
        deadBodies.Clear();
        Unit[] foundUnits = FindObjectsByType<Unit>(FindObjectsSortMode.None);

        foreach (var u in foundUnits)
        {
            if (u.isDead)
            {
                deadBodies.Add(u);
            }
            else
            {
                allUnits.Add(u);
            }
        }
    }

    public bool IsCellOccupiedByAliveUnit(Vector2Int coords)
    {
        foreach (var unit in allUnits)
        {
            if (unit != null && !unit.isDead && unit.gridPosition == coords)
            {
                return true;
            }
        }
        return false;
    }

    public void CheckBattleEndCondition()
    {
        if (isBattleOver) return;

        int alivePlayers = 0;
        int aliveEnemies = 0;
        foreach (var unit in allUnits)
        {
            if (unit != null && !unit.isDead)
            {
                if (unit.team == UnitTeam.Player) alivePlayers++;
                else if (unit.team == UnitTeam.Enemy) aliveEnemies++;
            }
        }
        // Победа: все враги мертвы
        if (aliveEnemies == 0 && alivePlayers > 0)
        {
            TriggerVictory();
        }
        // Поражение: все союзники мертвы
        else if (alivePlayers == 0)
        {
            TriggerDefeat();
        }
    }

    private bool HasDefeatedBoss()
    {
        foreach (var corpse in deadBodies)
        {
            if (corpse != null && corpse.team == UnitTeam.Enemy && corpse.IsBoss())
            {
                return true;
            }
        }
        return false;
    }

    private void TriggerVictory()
    {
        isBattleOver = true;
        int victoryReward = 15;
        RunManager.Points += victoryReward;

        bool isBossFight = (RunManager.CurrentNode != null && RunManager.CurrentNode.nodeType == NodeType.Boss) || HasDefeatedBoss();

        Debug.Log($"=== ПОБЕДА В БОЮ! {(isBossFight ? "(БОСС ПОВЕРЖЕН) " : "")}Начислено очков: +{victoryReward} ===");

        if (endTurnButton != null) endTurnButton.interactable = false;

        if (UnitSelectionController.Instance != null)
        {
            UnitSelectionController.Instance.DeselectCurrentUnit();
            UnitSelectionController.Instance.enabled = false;
        }

        if (UnitHUDManager.Instance != null)
        {
            if (isBossFight)
            {
                UnitHUDManager.Instance.ShowBossVictoryScreen();
            }
            else
            {
                UnitHUDManager.Instance.ShowVictoryScreen(victoryReward);
            }
        }
    }

    private void TriggerDefeat()
    {
        isBattleOver = true;
        Debug.Log("=== ПОРАЖЕНИЕ! ===");

        if (endTurnButton != null) endTurnButton.interactable = false;
        if (UnitSelectionController.Instance != null)
        {
            UnitSelectionController.Instance.DeselectCurrentUnit();
            UnitSelectionController.Instance.enabled = false;
        }
        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.ShowDefeatScreen();
        }
    }

    public Unit GetUnitAtCell(Vector2Int coords)
    {
        foreach (var unit in allUnits)
        {
            if (unit != null && !unit.isDead && unit.gridPosition == coords)
            {
                return unit;
            }
        }
        return null;
    }

    public Unit GetCorpseAtCell(Vector2Int coords)
    {
        foreach (var corpse in deadBodies)
        {
            if (corpse != null && corpse.isDead && corpse.gridPosition == coords)
            {
                return corpse;
            }
        }
        return null;
    }

    public Unit GetDeadEnemyAtCell(Vector2Int coords)
    {
        foreach (var corpse in deadBodies)
        {
            if (corpse != null && corpse.isDead && corpse.gridPosition == coords && corpse.team == UnitTeam.Enemy)
            {
                return corpse;
            }
        }
        return null;
    }

    public void EndPlayerTurn()
    {
        if (isBattleOver || currentState != GameTurnState.PlayerTurn)
        {
            return;
        }

        StartCoroutine(EnemyTurnRoutine());
    }

    private void StartPlayerTurn()
    {
        if (isBattleOver) return;

        currentState = GameTurnState.PlayerTurn;

        if (endTurnButton != null)
        {
            endTurnButton.interactable = true;
        }

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.UpdateTurnDisplay(GameTurnState.PlayerTurn, currentTurnNumber);
        }

        Debug.Log($"--- НАЧАЛО ХОДА ИГРОКА№ {currentTurnNumber} ---");

        foreach (var unit in allUnits)
        {
            if (unit != null && unit.team == UnitTeam.Player && !unit.isDead)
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

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.UpdateTurnDisplay(GameTurnState.EnemyTurn, currentTurnNumber);
        }

        if (UnitSelectionController.Instance != null)
        {
            UnitSelectionController.Instance.DeselectCurrentUnit();
        }

        Debug.Log("=== ХОД ПРОТИВНИКА ===");

        yield return new WaitForSeconds(0.5f);

        List<Unit> enemies = new List<Unit>();
        foreach (Unit unit in allUnits)
        {
            if (unit != null && unit.team == UnitTeam.Enemy && !unit.isDead)
            {
                enemies.Add(unit);
            }
        }

        if (enemies.Count > 0)
        {
            foreach (var enemy in enemies)
            {
                if (enemy.isDead || isBattleOver) continue;

                enemy.StartTurn();

                if (EnemyAI.Instance != null)
                {
                    yield return StartCoroutine(EnemyAI.Instance.ExecuteEnemyTurn(enemy, () => {
                    }));
                }

                yield return new WaitForSeconds(0.5f);
            }
        }

        currentTurnNumber++;
        StartPlayerTurn();
    }
}