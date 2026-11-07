using UnityEngine;
using System.Collections.Generic;

public enum NodeType
{
    Battle,
    Event,
    Merchant,
    Boss
}

[System.Serializable]
public class MapNode 
{
    public string id;
    public Vector2Int gridPosition;
    public NodeType nodeType;
    [System.NonSerialized]
    public List<MapNode> nextNodes = new List<MapNode>();
    public bool isVisited = false;
    public bool isAvailable = false;
}
