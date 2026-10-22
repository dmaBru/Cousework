using UnityEngine;

public class UnitSpawner : MonoBehaviour
{
    [Header("Ссылки")]
    public MapGenerator mapGenerator;
    public UnitVisualDatabase visualDatabase;
    public GameObject baseUnitPrefab;

    [Header("Юнит и место спавна")]
    public UnitBlueprint unitToSpawn;
    public Vector2Int spawnCoordinates = new Vector2Int(1, 1);
    public UnitTeam unitTeam = UnitTeam.Player;

    private void Start()
    {
        if(mapGenerator != null)
        {
            SpawnUnit();
        }
    }

    [ContextMenu("Spawn Test Unit")]
    public void SpawnUnit()
    {
        if(baseUnitPrefab == null || unitToSpawn == null || mapGenerator == null)
        {
            Debug.LogWarning("UnitSpawner не заполнен");
            return;
        }

        MapGenerator.CellData cell = mapGenerator.GetCell(spawnCoordinates);

        if (!cell.isWalkable || cell.hasStructure)
        {
            Debug.LogWarning($"Координаты {spawnCoordinates} заняты или непроходимы! Ищем ближайшую свободную клетку...");
            spawnCoordinates = FindNearestFreeCell(spawnCoordinates);
            cell = mapGenerator.GetCell(spawnCoordinates);
        }

        GameObject unitObj = Instantiate(baseUnitPrefab, cell.worldPosition, Quaternion.identity);

        Unit unit = unitObj.GetComponent<Unit>();
        if(unit != null)
        {
            unit .visualDatabase = visualDatabase;
            unit.team = unitTeam;
            unit.Initialize(unitToSpawn, spawnCoordinates, mapGenerator);
            Debug.Log($"Юнит {unitToSpawn.unitName} на координатах {spawnCoordinates}");
        }
    }

    private Vector2Int FindNearestFreeCell(Vector2Int startCoords)
    {
        Vector2Int bestCoords = startCoords;
        float minDistance = float.MaxValue;

        foreach (var kvp in mapGenerator.AllGridCells)
        {
            Vector2Int coords = kvp.Key;
            MapGenerator.CellData cellData = kvp.Value;

            // Проверяем, что клетка проходима и на ней нет структур
            if (cellData.isWalkable && !cellData.hasStructure)
            {
                // Для игрока ищем ближе к левому краю/началу, для врага — дальше
                float dist = Vector2.Distance(new Vector2(startCoords.x, startCoords.y), new Vector2(coords.x, coords.y));
                if (dist < minDistance)
                {
                    minDistance = dist;
                    bestCoords = coords;
                }
            }
        }
        return bestCoords;
    }
}
