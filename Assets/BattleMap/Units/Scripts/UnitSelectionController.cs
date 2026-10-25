using UnityEngine;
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
                                selectedUnit.UseAbilityOnTarget(clickedUnit, selectedAbility);
                                ClearHighlights();
                                DeselectCurrentUnit();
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
                        Debug.Log("Это вражеский юнит! Им нельзя управлять.");
                    }
                    return;
                }

                HexCellRef cellRef = hit.collider.GetComponentInParent<HexCellRef>();
                if (cellRef != null && selectedUnit != null)
                {

                    if (selectedAbility != null)
                    {
                        Debug.Log("Сначала примени способность или отмени её.");
                        return;
                    }

                    Vector2Int clickedCoords = cellRef.coordinates;

                    if (reachableCostMap.ContainsKey(clickedCoords))
                    {
                        List<Vector2Int> path = selectedUnit.BuildPathToTarget(clickedCoords, reachablePathMap);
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

    public void SelectAbility(AbilityData ability)
    {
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

        Debug.Log($"Выбрана способность: {ability.abilityName} | Радиус: {ability.range}");
    }

    private void ShowAbilityRangeHighlights(Vector2Int centerCoords, int range)
    {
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
                var cell = cellKvp.Value;
                GameObject prefabToUse = (attackHighlightPrefab != null) ? attackHighlightPrefab : moveHighlightPrefab;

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

    private void SelectUnit(Unit unit)
    {
        if (unit == null || unit.isDead) return;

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
