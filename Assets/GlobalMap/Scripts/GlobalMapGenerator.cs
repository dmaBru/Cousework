using UnityEngine;
using System.Collections.Generic;

public class GlobalMapGenerator : MonoBehaviour
{
    [Header("Размер карты")]
    [Range(4, 15)] public int mapLength = 8;
    [Range(1, 5)] public int maxWidth = 5;
    [Range(1, 4)] public int minStartNodes = 1;
    [Range(1, 4)] public int maxStartNodes = 4;

    [Header("Шансы типов узлов")]
    [Range(0, 100)] public int battleChance = 60;
    [Range(0, 100)] public int eventChance = 28;
    [Range(0, 100)] public int merchantChance = 12;

    public List<List<MapNode>> nodesByLayer = new List<List<MapNode>>();

    [ContextMenu("Генерация карты")]
    public List<List<MapNode>> GenerateMap()
    {
        nodesByLayer.Clear();
        CreateNodeStructure();
        ConnectNodes();
        PruneUnreachableNodes();
        AssignNodeTypes();

        Debug.Log($"Длина карты: {mapLength} Слоёв: {nodesByLayer.Count}");

        return nodesByLayer;
    }

    private void CreateNodeStructure()
    {
        for(int layer = 0; layer < mapLength; layer++)
        {
            List<MapNode> currentLayerNodes = new List<MapNode>();
            int countInLayer;

            if(layer == 0)
            {
                countInLayer = Random.Range(minStartNodes, maxStartNodes);
            }
            else if(layer == mapLength - 1)
            {
                countInLayer = 1;
            }
            else
            {
                countInLayer = GetRandomNodeCount();
            }

            for(int i = 0; i < countInLayer; i++)
            {
                MapNode node = new MapNode
                {
                    id = $"Node_{layer}_{i}",
                    gridPosition = new Vector2Int(i, layer),
                    isAvailable = (layer == 0)
                };
                currentLayerNodes.Add(node);
            }
            nodesByLayer.Add(currentLayerNodes);
        }
    }

    private void ConnectNodes()
    {
        for (int layer = 0; layer < mapLength - 1; layer++)
        {
            List<MapNode> currentLayer = nodesByLayer[layer];
            List<MapNode> nextLayer = nodesByLayer[layer + 1];

            int j = 0;

            for (int i = 0; i < currentLayer.Count; i++)
            {
                MapNode currentNode = currentLayer[i];

                if (!currentNode.nextNodes.Contains(nextLayer[j]))
                {
                    currentNode.nextNodes.Add(nextLayer[j]);
                }

                while (j < nextLayer.Count - 1 && (i == currentLayer.Count - 1 || Random.value > 0.5f))
                {
                    j++;
                    if (!currentNode.nextNodes.Contains(nextLayer[j]))
                    {
                        currentNode.nextNodes.Add(nextLayer[j]);
                    }
                }
            }
        }
    }

    private void PruneUnreachableNodes()
    {
        for(int layer = 1; layer < mapLength; layer++)
        {
            List<MapNode> previousLayer = nodesByLayer[layer - 1];
            List<MapNode> currentLayer = nodesByLayer[layer];

            HashSet<MapNode> reachableNodes = new HashSet<MapNode>();
            foreach(var prevNode in previousLayer)
            {
                foreach(var nextNode in prevNode.nextNodes)
                {
                    reachableNodes.Add(nextNode);
                }
            }

            currentLayer.RemoveAll(node => !reachableNodes.Contains(node));
        }
    }

    private void AssignNodeTypes()
    {
        for(int layer = 0; layer < mapLength; layer++)
        {
            foreach(var node in nodesByLayer[layer])
            {
                if(layer == 0)
                {
                    node.nodeType = NodeType.Battle;
                }
                else if(layer == mapLength - 1)
                {
                    node.nodeType = NodeType.Boss;
                }
                else if(layer == mapLength - 2) 
                {
                    node.nodeType = Random.value > 0.65f ? NodeType.Merchant : NodeType.Event;
                }
                else
                {
                    node.nodeType = GetRandomNodeType();
                }
            }
        }
    }

    private int GetRandomNodeCount()
    {
        float chance = Random.value;

        if(chance < 0.10f)
        {
            return 1;
        }
        else
        {
            return Random.Range(2, maxWidth + 1);
        }
    }

    private NodeType GetRandomNodeType()
    {
        float chance = Random.value;

        int totalWeight = battleChance + eventChance + merchantChance;
        int roll = Random.Range(0, totalWeight);

        if (roll < battleChance) return NodeType.Battle;
        if (roll < battleChance + eventChance) return NodeType.Event;
        return NodeType.Merchant;
    }
}