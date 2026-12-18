using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine.EventSystems;

public class UnitSelectionController : MonoBehaviour
{
    public static UnitSelectionController Instance { get; private set; }

    [Header("Ссылки")]
    public MapGenerator mapGenerator;
    public Camera mainCamera;

    [Header("Визуал")]
    public GameObject moveHighlightPrefab;

    [Header("Визуал атак")]
    public GameObject attackHighlightPrefab;

    private Unit selectedUnit;
    public AbilityData selectedAbility { get; private set; }

    private Dictionary<Vector2Int, int> reachableCostMap = new Dictionary<Vector2Int, int>();
    private Dictionary<Vector2Int, Vector2Int> reachablePathMap = new Dictionary<Vector2Int, Vector2Int>();
    private List<GameObject> activeHighlights = new List<GameObject>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if(mainCamera == null) mainCamera = Camera.main;
    }

    private void Update()
    {
        HandleHover();

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, ~0, QueryTriggerInteraction.Ignore))
            {
                Unit clickedUnit = hit.collider.GetComponentInParent<Unit>();
                HexCellRef cellRef = hit.collider.GetComponentInParent<HexCellRef>();

                if (TurnManager.Instance != null && TurnManager.Instance.currentState == GameTurnState.Deployment)
                {
                    HandleDeploymentClick(clickedUnit, cellRef);
                    return;
                }

                if (TurnManager.Instance != null && TurnManager.Instance.currentState != GameTurnState.PlayerTurn)
                {
                    return;
                }

                if (selectedUnit != null && selectedAbility != null && selectedAbility.targetsCorpse)
                {
                    Vector2Int targetCoords = clickedUnit != null ? clickedUnit.gridPosition : (cellRef != null ? cellRef.coordinates : new Vector2Int(-999, -999));
                    if (targetCoords.x != -999)
                    {
                        int distance = Mathf.Max(
                            Mathf.Abs(selectedUnit.gridPosition.x - targetCoords.x),
                            Mathf.Abs(selectedUnit.gridPosition.y - targetCoords.y),
                            Mathf.Abs((selectedUnit.gridPosition.x + selectedUnit.gridPosition.y) - (targetCoords.x + targetCoords.y))
                        );

                        if (distance <= selectedAbility.range)
                        {
                            Unit deadEnemy = (clickedUnit != null && clickedUnit.isDead && clickedUnit.team == UnitTeam.Enemy)
                                ? clickedUnit
                                : (TurnManager.Instance != null ? TurnManager.Instance.GetDeadEnemyAtCell(targetCoords) : null);

                            if (deadEnemy != null)
                            {
                                if (TurnManager.Instance != null && TurnManager.Instance.IsCellOccupiedByAliveUnit(targetCoords))
                                {
                                    Debug.Log("Нельзя воскресить: клетка уже занята живым юнитом!");
                                    return;
                                }

                                ExecuteResurrectAbility(selectedAbility, deadEnemy);
                            }
                            else
                            {
                                Debug.Log("В этой клетке нет трупа врага для воскрешения!");
                            }
                        }
                        else
                        {
                            Debug.Log("Труп врага вне досягаемости способности (радиус 2)!");
                        }
                    }
                    return;
                }

                if (clickedUnit != null)
                {

                    if (selectedUnit != null && selectedAbility != null)
                    {
                        if (clickedUnit != selectedUnit && !clickedUnit.isDead)
                        {
                            int distance = Mathf.Max(
                                Mathf.Abs(selectedUnit.gridPosition.x - clickedUnit.gridPosition.x),
                                Mathf.Abs(selectedUnit.gridPosition.y - clickedUnit.gridPosition.y),
                                Mathf.Abs((selectedUnit.gridPosition.x + selectedUnit.gridPosition.y) - (clickedUnit.gridPosition.x + clickedUnit.gridPosition.y))
                            );

                            if (distance <= selectedAbility.range)
                            {
                                if (selectedAbility.range <= 1 && mapGenerator != null)
                                {
                                    int h1 = mapGenerator.GetCell(selectedUnit.gridPosition).heightLevel;
                                    int h2 = mapGenerator.GetCell(clickedUnit.gridPosition).heightLevel;
                                    if (Mathf.Abs(h1 - h2) > 1)
                                    {
                                        Debug.Log("Нельзя атаковать в ближнем бою при разнице высот больше 1!");
                                        return;
                                    }
                                }

                                if (selectedAbility.targetsGround)
                                {
                                    ExecuteAreaAbility(selectedAbility, clickedUnit.gridPosition);
                                }

                                else
                                {
                                    if (selectedAbility.targetsAllyOnly && clickedUnit.team != selectedUnit.team)
                                    {
                                        Debug.Log("Эту способность можно применить только на союзного миньона!");
                                        return;
                                    }
                                    if (selectedAbility.targetsEnemyOnly && clickedUnit.team == selectedUnit.team)
                                    {
                                        Debug.Log("Эту способность можно применить только на врага!");
                                        return;
                                    }

                                    selectedUnit.UseAbilityOnTarget(clickedUnit, selectedAbility);
                                    ClearHighlights();
                                    DeselectCurrentUnit();
                                }
                            }
                            else
                            {
                                Debug.Log("Цель вне досягаемости способности!");
                            }
                        }
                        return;
                    }

                    if (clickedUnit.team == UnitTeam.Player)
                    {
                        if (!clickedUnit.isDead)
                        {
                            SelectUnit(clickedUnit);
                        }
                        else
                        {
                            Debug.Log("Этот юнит мертв и не может действовать!");
                        }
                    }
                    else
                    {
                        if (UnitHUDManager.Instance != null)
                        {
                            UnitHUDManager.Instance.ShowUnitHUD(clickedUnit);
                        }
                    }
                    return;
                }

                if (cellRef != null && selectedUnit != null)
                {
                    if (selectedAbility != null)
                    {
                        if (selectedAbility.targetsGround)
                        {
                            Vector2Int clickedCoords = cellRef.coordinates;
                            int distance = Mathf.Max(
                                Mathf.Abs(selectedUnit.gridPosition.x - clickedCoords.x),
                                Mathf.Abs(selectedUnit.gridPosition.y - clickedCoords.y),
                                Mathf.Abs((selectedUnit.gridPosition.x + selectedUnit.gridPosition.y) - (clickedCoords.x + clickedCoords.y))
                            );
                            if (distance <= selectedAbility.range)
                            {
                                ExecuteAreaAbility(selectedAbility, clickedCoords);
                            }
                            else
                            {
                                Debug.Log("Клетка вне дальности способности!");
                            }
                        }
                        else
                        {
                            Debug.Log("Сначала примените способность по цели или отмените её (ПКМ).");
                        }
                        return;
                    }
                    Vector2Int clickedCoordsMove = cellRef.coordinates;
                    if (reachableCostMap.ContainsKey(clickedCoordsMove))
                    {
                        List<Vector2Int> path = selectedUnit.BuildPathToTarget(clickedCoordsMove, reachablePathMap);
                        selectedUnit.MoveTo(path);
                        ClearHighlights();
                        DeselectCurrentUnit();
                    }
                }
            }
        }

        if (Input.GetMouseButtonDown(1))
        {
            DeselectCurrentUnit();
        }
    }

    private void HandleHover()
    {
        if (mainCamera == null) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            UnitHoverBar.Instance.Hide();
            return;
        }
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, ~0, QueryTriggerInteraction.Ignore))
        {
            Unit hovered = hit.collider.GetComponentInParent<Unit>();
            if (hovered != null && !hovered.isDead && hovered.team == UnitTeam.Enemy)
            {
                UnitHoverBar.Instance.Show(hovered, selectedUnit, selectedAbility, mapGenerator);
                return;
            }
        }
        UnitHoverBar.Instance.Hide();
    }

    private void HandleDeploymentClick(Unit clickedUnit, HexCellRef cellRef)
    {
        if (clickedUnit != null && clickedUnit.team == UnitTeam.Player)
        {
            if (selectedUnit != null && selectedUnit != clickedUnit)
            {
                SwapDeploymentUnits(selectedUnit, clickedUnit);
                ClearHighlights();
                DeselectCurrentUnit();
                return;
            }
            SelectUnitForDeployment(clickedUnit);
            return;
        }
        if (cellRef != null && selectedUnit != null)
        {
            selectedAbility = null;

            Vector2Int targetCoords = cellRef.coordinates;
            int col = targetCoords.x + (targetCoords.y >> 1);

            if (col < mapGenerator.playerSpawnWidth)
            {
                MapGenerator.CellData cell = mapGenerator.GetCell(targetCoords);
                if (cell.isWalkable && !cell.hasStructure)
                {
                    Unit occupyingUnit = TurnManager.Instance.GetUnitAtCell(targetCoords);
                    if (occupyingUnit != null && occupyingUnit.team == UnitTeam.Player)
                    {
                        SwapDeploymentUnits(selectedUnit, occupyingUnit);
                    }
                    else if (occupyingUnit == null)
                    {
                        selectedUnit.SetGridPosition(targetCoords);
                    }
                    ClearHighlights();
                    DeselectCurrentUnit();
                }
            }
        }
    }

    private void ExecuteResurrectAbility(AbilityData ability, Unit deadEnemy)
    {
        if (selectedUnit == null || selectedUnit.isDead || deadEnemy == null) return;
        if (selectedUnit.runtimeStats.currentAp < ability.apCost)
        {
            Debug.Log("Недостаточно AP для воскрешения!");
            return;
        }

        ClearHighlights();
        Unit user = selectedUnit;
        DeselectCurrentUnit();

        StartCoroutine(user.ExecuteResurrectRoutine(deadEnemy, ability));
    }

    private void ExecuteAreaAbility(AbilityData ability, Vector2Int centerCoords)
    {
        if (selectedUnit == null || selectedUnit.isDead) return;
        if (selectedUnit.runtimeStats.currentAp < ability.apCost)
        {
            Debug.Log("Недостаточно AP!");
            return;
        }
        StartCoroutine(ExecuteAreaAbilityRoutine(selectedUnit, ability, centerCoords));
    }

    private IEnumerator ExecuteAreaAbilityRoutine(Unit user, AbilityData ability, Vector2Int centerCoords)
    {
        ClearHighlights();
        DeselectCurrentUnit();

        yield return StartCoroutine(user.ExecuteAbilityOnCellRoutine(centerCoords, mapGenerator, ability));

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.UpdateStatsDisplay();
        }
    }

    public void SelectUnitForDeployment(Unit unit)
    {
        if (unit == null || unit.isDead) return;

        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.PlayUnitSelect();
        }

        selectedUnit = unit;
        selectedAbility = null;
        ClearHighlights();
        List<Vector2Int> deploymentCells = new List<Vector2Int>();

        int maxCol = mapGenerator.playerSpawnWidth;
        foreach (var kvp in mapGenerator.AllGridCells)
        {
            Vector2Int coords = kvp.Key;
            var cell = kvp.Value;

            int col = coords.x + (coords.y >> 1);

            if (col < maxCol && cell.isWalkable && !cell.hasStructure)
            {
                deploymentCells.Add(coords);
            }
        }

        ShowHighlights(deploymentCells);

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.ShowUnitHUD(unit);
        }
    }

    private void SwapDeploymentUnits(Unit a, Unit b)
    {
        Vector2Int posA = a.gridPosition;
        Vector2Int posB = b.gridPosition;
        a.SetGridPosition(posB);
        b.SetGridPosition(posA);
        Debug.Log($"[Расстановка] {a.blueprint.unitName} и {b.blueprint.unitName} поменялись местами.");
    }

    public void SelectAbility(AbilityData ability)
    {
        if (TurnManager.Instance != null && TurnManager.Instance.currentState == GameTurnState.Deployment)
        {
            Debug.Log("Нельзя использовать способности во время фазы расстановки!");
            return;
        }

        if (selectedUnit == null || selectedUnit.isDead) return;

        if (selectedUnit.runtimeStats.currentAp < ability.apCost)
        {
            Debug.Log("Недостаточно AP для использования этой способности!");
            return;
        }

        if (ability.range == 0)
        {
            selectedUnit.UseAbilityOnTarget(selectedUnit, ability);
            ClearHighlights();
            DeselectCurrentUnit();
            return;
        }

        selectedAbility = ability;
        ClearHighlights();

        ShowAbilityRangeHighlights(selectedUnit.gridPosition, ability.range);

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.ShowAbilityAPPreview(ability);
        }

        Debug.Log($"Выбрана способность: {ability.abilityName} | Радиус: {ability.range}");
    }

    public void CancelAbilitySelection()
    {
        selectedAbility = null;
        ClearHighlights();
        if (selectedUnit != null)
        {
            reachablePathMap = selectedUnit.GetReachableCellsWithPath(out reachableCostMap);
            ShowHighlights(reachableCostMap.Keys);
            if (UnitHUDManager.Instance != null)
            {
                UnitHUDManager.Instance.UpdateStatsDisplay();
            }
        }
    }

    private void ShowAbilityRangeHighlights(Vector2Int centerCoords, int range)
    {
        int hCenter = (mapGenerator != null) ? mapGenerator.GetCell(centerCoords).heightLevel : 0;

        foreach (var cellKvp in mapGenerator.AllGridCells)
        {
            Vector2Int coords = cellKvp.Key;


            int distance = Mathf.Max(
                Mathf.Abs(centerCoords.x - coords.x),
                Mathf.Abs(centerCoords.y - coords.y),
                Mathf.Abs((centerCoords.x + centerCoords.y) - (coords.x + coords.y))
            );

            if (distance <= range && distance > 0)
            {
                if (range <= 1 && Mathf.Abs(hCenter - cellKvp.Value.heightLevel) > 1)
                {
                    continue;
                }

                var cell = cellKvp.Value;
                bool useFriendlyHighlight = selectedAbility != null && selectedAbility.targetsAllyOnly && !selectedAbility.targetsGround;
                GameObject prefabToUse = useFriendlyHighlight
                    ? ((moveHighlightPrefab != null) ? moveHighlightPrefab : attackHighlightPrefab)
                    : ((attackHighlightPrefab != null) ? attackHighlightPrefab : moveHighlightPrefab);

                if (prefabToUse != null)
                {
                    GameObject hl = Instantiate(prefabToUse, cell.worldPosition + Vector3.up * 0.5f, Quaternion.identity, transform);
                    activeHighlights.Add(hl);
                }
            }
        }
    }

    public void DeselectCurrentUnit()
    {
        ClearHighlights();
        selectedUnit = null;
        selectedAbility = null;

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.HideHUD();
        }
    }

    public void CheckAndDeselectDeadUnit(Unit deadUnit)
    {
        if (selectedUnit == deadUnit)
        {
            DeselectCurrentUnit();
        }
    }

    public Unit SelectedUnit => selectedUnit;

    public void SelectUnit(Unit unit)
    {
        if (unit == null || unit.isDead || unit.isMoving || unit.isAttacking) return;

        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.PlayUnitSelect();
        }

        if (TurnManager.Instance != null && TurnManager.Instance.currentState == GameTurnState.Deployment)
        {
            SelectUnitForDeployment(unit);
            return;
        }

        selectedUnit = unit;
        selectedAbility = null;
        ClearHighlights();

        reachablePathMap = unit.GetReachableCellsWithPath(out reachableCostMap);
        ShowHighlights(reachableCostMap.Keys);

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.ShowUnitHUD(unit);
        }

        Debug.Log($"Выбран юнит: {unit.blueprint.unitName} | Доступно AP: {unit.runtimeStats.currentAp}");

    }

    private void ShowHighlights(IEnumerable<Vector2Int> coordsList)
    {
        foreach (var coords in coordsList)
        {
            var cell = mapGenerator.GetCell(coords);
            if(moveHighlightPrefab != null)
            {
                GameObject hl = Instantiate(moveHighlightPrefab, cell.worldPosition + Vector3.up * 0.5f, Quaternion.identity, transform);
                activeHighlights.Add(hl);
            }
        }
    }

    private void ClearHighlights()
    {
        foreach (var hl in activeHighlights)
        {
            if (hl != null) Destroy(hl);
        }
        activeHighlights.Clear();
    }
}
