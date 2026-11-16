using System.Collections.Generic;
using UnityEngine;

public class UnitSpawner : MonoBehaviour
{
    [Header("Ссылки")]
    public MapGenerator mapGenerator;
    public UnitVisualDatabase visualDatabase;
    public GameObject baseUnitPrefab;

    [Header("Некромант (всегда участвует в бою)")]
    public UnitBlueprint necromancerBlueprint;

    [Header("Настройки спавна игрока")]
    public UnitTeam unitTeam = UnitTeam.Player;
    [Tooltip("Резервные юниты, если сцена запускается напрямую без глобальной карты")]
    public List<UnitBlueprint> fallbackRoster = new List<UnitBlueprint>();

    [Header("Одиночный спавн (для врагов)")]
    public UnitBlueprint singleUnitToSpawn;
    public Vector2Int spawnCoordinates = new Vector2Int(5, 4);

    private void Start()
    {
        if(mapGenerator != null)
        {
            if (unitTeam == UnitTeam.Player)
            {
                SpawnPlayerSquad();
            }
            else
            {
                SpawnEnemySquad();
            }
        }
    }

    #region Спавн отряда с глобальной карты

    private struct PlayerSpawnEntry
    {
        public UnitBlueprint blueprint;
        public string squadUnitUid;
    }

    public void SpawnPlayerSquad()
    {
        if (baseUnitPrefab == null || mapGenerator == null)
        {
            Debug.LogWarning("[UnitSpawner] Не задан базовый префаб или MapGenerator!");
            return;
        }

        List<PlayerSpawnEntry> unitsToSpawn = new List<PlayerSpawnEntry>();

        // 1. Командир (Некромант)
        if (necromancerBlueprint != null)
        {
            unitsToSpawn.Add(new PlayerSpawnEntry { blueprint = necromancerBlueprint, squadUnitUid = null });
        }

        // 2. Выбранные миньоны из глобального ростера
        var selectedSquad = SquadManager.SelectedSquadUnits;
        if (selectedSquad != null && selectedSquad.Count > 0)
        {
            foreach (var su in selectedSquad)
            {
                if (su != null && su.blueprint != null)
                {
                    unitsToSpawn.Add(new PlayerSpawnEntry { blueprint = su.blueprint, squadUnitUid = su.uid });
                }
            }
        }
        else if (fallbackRoster != null && fallbackRoster.Count > 0)
        {
            foreach (var bp in fallbackRoster)
            {
                if (bp != null) unitsToSpawn.Add(new PlayerSpawnEntry { blueprint = bp, squadUnitUid = null });
            }
        }
        else if (singleUnitToSpawn != null)
        {
            unitsToSpawn.Add(new PlayerSpawnEntry { blueprint = singleUnitToSpawn, squadUnitUid = null });
        }

        HashSet<Vector2Int> usedCoords = new HashSet<Vector2Int>();
        int maxZoneX = mapGenerator.playerSpawnWidth;

        foreach (var entry in unitsToSpawn)
        {
            if (entry.blueprint == null) continue;
            Vector2Int freeCoord = FindFreeCellInDeploymentZone(usedCoords, maxZoneX);
            if (freeCoord == new Vector2Int(-999, -999))
            {
                Debug.LogWarning("[UnitSpawner] Недостаточно свободных клеток в зоне расстановки!");
                break;
            }
            usedCoords.Add(freeCoord);
            SpawnUnitInstance(entry.blueprint, freeCoord, UnitTeam.Player, entry.squadUnitUid);
        }
    }

    #endregion

    #region Спавн одного юнита(навсякий случай)
    public void SpawnSingleUnit()
    {
        if (baseUnitPrefab == null || singleUnitToSpawn == null || mapGenerator == null) return;
        MapGenerator.CellData cell = mapGenerator.GetCell(spawnCoordinates);
        Vector2Int targetCoords = spawnCoordinates;
        if (!cell.isWalkable || cell.hasStructure)
        {
            targetCoords = FindNearestFreeCell(spawnCoordinates);
        }
        SpawnUnitInstance(singleUnitToSpawn, targetCoords, unitTeam);
    }

    private Unit SpawnUnitInstance(UnitBlueprint bp, Vector2Int coords, UnitTeam team, string squadUid = null)
    {
        MapGenerator.CellData cell = mapGenerator.GetCell(coords);
        GameObject unitObj = Instantiate(baseUnitPrefab, cell.worldPosition, Quaternion.identity);
        Unit unit = unitObj.GetComponent<Unit>();
        if (unit != null)
        {
            unit.visualDatabase = visualDatabase;
            unit.team = team;
            unit.squadUnitUid = squadUid;
            unit.Initialize(bp, coords, mapGenerator);
            Debug.Log($"[UnitSpawner] Заспавнен {bp.unitName} ({team}) на клетке {coords}" + (!string.IsNullOrEmpty(squadUid) ? $" [UID: {squadUid}]" : ""));
        }
        return unit;
    }

    #endregion

    private Vector2Int FindFreeCellInDeploymentZone(HashSet<Vector2Int> used, int maxX)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        foreach (var kvp in mapGenerator.AllGridCells)
        {
            Vector2Int coords = kvp.Key;
            var cell = kvp.Value;

            int col = coords.x + (coords.y >> 1);

            if (col < maxX && cell.isWalkable && !cell.hasStructure && !used.Contains(coords))
            {
                if (TurnManager.Instance != null && TurnManager.Instance.IsCellOccupiedByAliveUnit(coords))
                    continue;
                candidates.Add(coords);
            }
        }
        if (candidates.Count == 0) return new Vector2Int(-999, -999);
        return candidates[Random.Range(0, candidates.Count)];
    }

    private Vector2Int FindNearestFreeCell(Vector2Int startCoords)
    {
        Vector2Int bestCoords = startCoords;
        float minDistance = float.MaxValue;

        foreach (var kvp in mapGenerator.AllGridCells)
        {
            Vector2Int coords = kvp.Key;
            MapGenerator.CellData cellData = kvp.Value;

            if (cellData.isWalkable && !cellData.hasStructure)
            {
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

    #region Спавн отряда врагов

    public void SpawnEnemySquad()
    {
        if (baseUnitPrefab == null || mapGenerator == null)
        {
            Debug.LogWarning("[UnitSpawner] Не задан базовый префаб или MapGenerator для врагов!");
            return;
        }
        int nodeIndex = RunManager.CurrentNodeIndex;
        int enemyCount = Mathf.Max(1, Mathf.RoundToInt(nodeIndex * 1.5f));
        Debug.Log($"[UnitSpawner] Спавн противников для узла #{nodeIndex}: количество = {enemyCount}");
        HashSet<Vector2Int> usedCoords = new HashSet<Vector2Int>();
        for (int i = 0; i < enemyCount; i++)
        {
            UnitBlueprint bp = GetEnemyBlueprint(i);
            if (bp == null)
            {
                Debug.LogWarning("[UnitSpawner] Нет назначенного UnitBlueprint для врага!");
                break;
            }
            Vector2Int spawnCoords = FindFreeCellForEnemy(usedCoords);
            if (spawnCoords == new Vector2Int(-999, -999))
            {
                Debug.LogWarning("[UnitSpawner] Не найдено свободной клетки для спавна врага!");
                break;
            }
            usedCoords.Add(spawnCoords);
            SpawnUnitInstance(bp, spawnCoords, UnitTeam.Enemy);
        }
    }

    private UnitBlueprint GetEnemyBlueprint(int index)
    {
        if (fallbackRoster != null && fallbackRoster.Count > 0)
        {
            return fallbackRoster[index % fallbackRoster.Count];
        }
        if (singleUnitToSpawn != null)
        {
            return singleUnitToSpawn;
        }
        return null;
    }

    private Vector2Int FindFreeCellForEnemy(HashSet<Vector2Int> used)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        int targetMinCol = Mathf.Max(mapGenerator.playerSpawnWidth + 4, mapGenerator.gridWidth - 6);
        foreach (var kvp in mapGenerator.AllGridCells)
        {
            Vector2Int coords = kvp.Key;
            var cell = kvp.Value;
            int col = coords.x + (coords.y >> 1);
            if (col >= targetMinCol && cell.isWalkable && !cell.hasStructure && !used.Contains(coords))
            {
                if (TurnManager.Instance != null && TurnManager.Instance.IsCellOccupiedByAliveUnit(coords))
                    continue;
                candidates.Add(coords);
            }
        }

        if (candidates.Count == 0)
        {
            int fallbackMinCol = mapGenerator.playerSpawnWidth + 3;
            foreach (var kvp in mapGenerator.AllGridCells)
            {
                Vector2Int coords = kvp.Key;
                var cell = kvp.Value;
                int col = coords.x + (coords.y >> 1);
                if (col >= fallbackMinCol && cell.isWalkable && !cell.hasStructure && !used.Contains(coords))
                {
                    if (TurnManager.Instance != null && TurnManager.Instance.IsCellOccupiedByAliveUnit(coords))
                        continue;
                    candidates.Add(coords);
                }
            }
        }

        if (candidates.Count == 0) return new Vector2Int(-999, -999);
        return candidates[Random.Range(0, candidates.Count)];
    }

    #endregion

}
