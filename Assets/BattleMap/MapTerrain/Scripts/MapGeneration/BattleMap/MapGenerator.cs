using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PropSettings
{
    public string name = "Prop name";
    public GameObject prefab;
    [Range(0f, 1f)] public float spawnChance = 0.05f;
    public bool blockMovement = true;
    public int minHeight = 0;
    public int maxHeight = 2;
}

public class MapGenerator : MonoBehaviour
{
    public struct CellData
    {
        public Vector3 worldPosition;
        public int heightLevel;
        public bool isWalkable;
        public bool hasStructure;
        public GameObject tileInstance;
    }

    [Header("Размеры карты")]
    public int gridWidth = 20;
    public int gridHeight = 20;
    public float heightStep = 0.5f;

    [Header("Настройки рельефа")]
    public float noiseScale = 0.1f;
    public int maxTerrainHeight = 3;

    [Header("Зона спавна игрока")]
    public int playerSpawnWidth = 3;

    [Header("Префабы")]
    public GameObject hexTilePrefab;
    public List<GameObject> poiPrefabs;
    public List<PropSettings> environmentProps;

    [Header("Геометрия гексов")]
    public bool isFlatTopped = true;
    public float hexRadius = 1.0f;
    public float propYOffset = 0f;


    private Dictionary<Vector2Int, CellData> grid = new Dictionary<Vector2Int, CellData>();

    private void Awake()
    {
        GenerateMap();
    }

    [ContextMenu("Generate Map")]
    public void GenerateMap()
    {
        ClearMap();
        CreateGridData();
        ApplyHeightmap();
        PlacePOIs();
        PlaceEnvironmentProps();
        InstantiateTiles();
        OptimizePerformance();
    }

    private void CreateGridData()
    {
        grid.Clear();

        for (int r = 0; r < gridHeight; r++)
        {
            int rOffset = r >> 1;
            for(int q = -rOffset; q < gridWidth - rOffset; q++)
            {
                CellData cell = new CellData
                {
                    isWalkable = true,
                    hasStructure = false
                };
                grid.Add(new Vector2Int(q, r), cell);
            }
        }
    }

    private void ApplyHeightmap()
    {
        float seed = Random.Range(0f, 100f);
        List<Vector2Int> keys = new List<Vector2Int>(grid.Keys);

        foreach(var coords in keys)
        {
            CellData cell = grid[coords];

            float sampleX = (coords.x + seed) * noiseScale;
            float sampleY = (coords.y + seed) * noiseScale;
            float noiseValue = Mathf.PerlinNoise(sampleX, sampleY);

            int height = Mathf.FloorToInt(noiseValue * (maxTerrainHeight + 1));

            int col = coords.x + (coords.y >> 1);

            if (col < playerSpawnWidth)
            {
                height = Mathf.Min(height, 1);
            }

            cell.heightLevel = height;
            cell.worldPosition = AxialToWorld(coords.x, coords.y, height);
            grid[coords] = cell;
        }
    }

    private void PlacePOIs()
    {
        if (poiPrefabs == null || poiPrefabs.Count == 0) return;

        int poisToSpawn = Random.Range(1, 4);
        int attempts = 0;

        while(poisToSpawn > 0 && attempts < 100)
        {
            attempts++;
            int randQ = Random.Range(playerSpawnWidth + 3, gridWidth - 5);
            int randR = Random.Range(3, gridHeight - 5);
            Vector2Int centerCoords = new Vector2Int(randQ, randR);

            if (!grid.ContainsKey(centerCoords)) continue;

            GameObject selectedPrefab = poiPrefabs[Random.Range(0, poiPrefabs.Count)];
            POITemplate poi = selectedPrefab.GetComponent<POITemplate>();

            if(poi != null && CanPlacePOI(centerCoords, poi))
            {
                int baseHeight = grid[centerCoords].heightLevel;

                foreach(var hexData in poi.hexPattern)
                {
                    Vector2Int targetCoords = centerCoords + hexData.offset;
                    CellData cell = grid[targetCoords];

                    int finalHeight = poi.flattenTerrain ? baseHeight + hexData.heightOffset : cell.heightLevel + hexData.heightOffset;
                    cell.heightLevel = finalHeight;
                    cell.worldPosition = AxialToWorld(targetCoords.x, targetCoords.y, finalHeight);

                    cell.isWalkable = hexData.isWalkable;
                    cell.hasStructure = true;

                    grid[targetCoords] = cell;

                    if (hexData.propPrefab != null)
                    {
                        Vector3 spawnPosition = cell.worldPosition + Vector3.up * (propYOffset + hexData.propYOffset);
                        Instantiate(hexData.propPrefab, spawnPosition, Quaternion.identity, transform);
                    }
                }

                poisToSpawn--;
            }
        }
    }

    private bool CanPlacePOI(Vector2Int center, POITemplate poi)
    {
        int margin = 2;

        foreach (var hexData in poi.hexPattern)
        {
            Vector2Int checkCoords = center + hexData.offset;

            for (int dq = -margin; dq <= margin; dq++)
            {
                for (int dr = -margin; dr <= margin; dr++)
                {
                    Vector2Int neighbor = checkCoords + new Vector2Int(dq, dr);

                    if (!grid.ContainsKey(neighbor) || grid[neighbor].hasStructure || neighbor.x <= playerSpawnWidth)
                    {
                        return false;
                    }
                }
            }
        }
        return true;
    }

    private void PlaceEnvironmentProps()
    {
        if (environmentProps == null || environmentProps.Count == 0) return;

        List<Vector2Int> keys = new List<Vector2Int>(grid.Keys);

        foreach(var coords in keys)
        {
            CellData cell = grid[coords];
            int col = coords.x + (coords.y >> 1);

            if (col < playerSpawnWidth || cell.hasStructure || !cell.isWalkable)
            {
                continue;
            }

            foreach(var prop in environmentProps)
            {
                if(cell.heightLevel < prop.minHeight || cell.heightLevel > prop.maxHeight)
                {
                    continue;
                }

                if(Random.value <= prop.spawnChance)
                {
                    Quaternion propRotation = Quaternion.Euler(0, Random.Range(0, 6) * 60f, 0);
                    Vector3 spawnPosition = cell.worldPosition + Vector3.up * propYOffset;
                    Instantiate(prop.prefab, spawnPosition, propRotation, transform);

                    if (prop.blockMovement)
                    {
                        cell.isWalkable = false;
                        grid[coords] = cell; 
                    }

                    break;
                }
            }
        }
    }

    private void InstantiateTiles()
    {
        List<Vector2Int> keys = new List<Vector2Int>(grid.Keys);

        foreach(var coords in keys)
        {
            CellData cell = grid[coords];
            GameObject tile = Instantiate(hexTilePrefab, cell.worldPosition, Quaternion.identity, transform);

            HexCellRef cellRef = tile.GetComponent<HexCellRef>();
            if (cellRef != null)
            {
                cellRef.coordinates = coords;
            }

            cell.tileInstance = tile;
            grid[coords] = cell;
        }
    }

    private void OptimizePerformance()
    {
        StaticBatchingUtility.Combine(gameObject);
    }

    private void ClearMap()
    {
        for(int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }
        grid.Clear();
    }

    public CellData GetCell(Vector2Int coords)
    {
        if(grid.ContainsKey(coords))
            return grid[coords];

        return default;
    }

    public Dictionary<Vector2Int, CellData> AllGridCells
    {
        get { return grid; }
    }

    public Vector3 AxialToWorld(int q, int r, int height)
    {
        float x, z;

        if (isFlatTopped)
        {
            x = hexRadius * 1.5f * q;
            z = hexRadius * Mathf.Sqrt(3f) * (r + q / 2f);
        }
        else
        {
            x = hexRadius * Mathf.Sqrt(3f) * (q + r / 2f);
            z = hexRadius * 1.5f * r;
        }
        float y = height * heightStep;
        return new Vector3(x, y, z);
    }

}
