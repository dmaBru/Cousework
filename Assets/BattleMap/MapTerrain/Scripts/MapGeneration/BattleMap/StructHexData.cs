using UnityEngine;

[System.Serializable]
public class StructHexData
{
    public Vector2Int offset;
    public int heightOffset = 1;
    public bool isWalkable = true;
    public GameObject propPrefab;
    public float propYOffset;
}
