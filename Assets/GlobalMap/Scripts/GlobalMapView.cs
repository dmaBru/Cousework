using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Collections;

public class GlobalMapView : MonoBehaviour
{
    public static GlobalMapView Instance { get; private set; }

    [Header("Компоненты")]
    public GlobalMapGenerator generator;
    public RectTransform contentTransform;
    public ScrollRect scrollRect;
    public GameObject nodePrefab;

    [Header("Сетка UI")]
    public float stepY = 100f;
    public float trackWidth = 90f;
    public float randomJitterX = 20f;
    public float randomJitterY = 12f;
    public float lineThickness = 4f;
    public float bottomPadding = 60f;
    public Color lineColor = new Color(0.4f, 0.4f, 0.4f, 0.8f);

    private Dictionary<MapNode, Vector2> nodePositions = new Dictionary<MapNode, Vector2>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    [Header("Тестирование")]
    [Tooltip("Если включено, клик по обычному узлу битвы сразу засчитывает победу (Босс не пропускается)")]
    public bool skipBattleNodesExceptBoss = false;

    #region Тестовая для скипа битв

    public void ToggleSkipBattleNodesExceptBoss()
    {
        skipBattleNodesExceptBoss = !skipBattleNodesExceptBoss;
        Debug.Log($"[GlobalMapView] Пропуск узлов битвы (кроме Босса): {(skipBattleNodesExceptBoss ? "ВКЛЮЧЕН" : "ВЫКЛЮЧЕН")}");
    }

    [ContextMenu("Пропустить все узлы битвы до Босса (сейчас)")]
    public void SkipAllBattleNodesToBoss()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[GlobalMapView] Мгновенный пропуск узлов работает только в Play Mode.");
            return;
        }

        var layers = RunManager.CurrentMapLayers;
        if (layers == null || layers.Count == 0) return;

        int bossLayerIdx = layers.Count - 1;
        int skippedBattles = 0;

        for (int step = 0; step < layers.Count; step++)
        {
            MapNode candidate = null;
            for (int l = 0; l < bossLayerIdx; l++)
            {
                MapNode fallback = null;
                foreach (var node in layers[l])
                {
                    if (node == null || !node.isAvailable || node.isVisited) continue;
                    if (node.nodeType == NodeType.Battle)
                    {
                        candidate = node;
                        break;
                    }
                    if (fallback == null) fallback = node;
                }
                if (candidate != null) break;
                if (fallback != null)
                {
                    candidate = fallback;
                    break;
                }
            }

            if (candidate == null) break;

            RunManager.CurrentNode = candidate;
            if (candidate.nodeType == NodeType.Battle)
            {
                RunManager.Points += 15;
                skippedBattles++;
            }
            RunManager.CompleteCurrentNode();
        }

        RefreshNodeVisuals();
        if (scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }
        Debug.Log($"[GlobalMapView] Узлы до Босса пропущены (битв: {skippedBattles}). Узел Босса открыт для боя!");
    }

    public void RefreshNodeVisuals()
    {
        MapNodeUI[] allNodes = contentTransform.GetComponentsInChildren<MapNodeUI>();
        foreach (var nodeUI in allNodes)
        {
            if (nodeUI != null && nodeUI.NodeData != null)
            {
                nodeUI.Setup(nodeUI.NodeData);
            }
        }
    }

    #endregion

    private void Start()
    {
        RenderMap();
    }

    [ContextMenu("Пересоздать карту")]
    public void RenderMap()
    {
        foreach(Transform child in contentTransform)
        {
            Destroy(child.gameObject);
        }
        nodePositions.Clear();

        List<List<MapNode>> mapData;

        if (RunManager.HasActiveRun)
        {
            mapData = RunManager.CurrentMapLayers;
        }
        else
        {
            mapData = generator.GenerateMap();
            RunManager.StartNewRun(mapData);
        }

        float totalHeight = ((mapData.Count - 1) * stepY) + bottomPadding + 100f;
        contentTransform.sizeDelta = new Vector2(contentTransform.sizeDelta.x, totalHeight);

        contentTransform.anchoredPosition = Vector2.zero;
        
        for(int layer = 0; layer < mapData.Count; layer++)
        {
            List<MapNode> layerNodes = mapData[layer];
            float nodeCount = layerNodes.Count;

            for(int i = 0; i < nodeCount; i++)
            {
                MapNode node = layerNodes[i];

                float basePointX = (i - (nodeCount - 1) / 2f) * trackWidth;

                Random.InitState(node.id.GetHashCode());
                float offsetX = Random.Range(-randomJitterX, randomJitterX);
                float offsetY = Random.Range(-randomJitterY, randomJitterY);

                if(layer == 0 || layer == mapData.Count - 1)
                {
                    offsetX = 0;
                    offsetY = 0;
                }

                Vector2 finalPos = new Vector2(basePointX + offsetX, (layer * stepY) + bottomPadding + offsetY);
                nodePositions.Add(node, finalPos);

                GameObject nodeObj = Instantiate(nodePrefab, contentTransform);
                RectTransform rect = nodeObj.GetComponent<RectTransform>();
                rect.anchoredPosition = finalPos;

                MapNodeUI nodeUI = nodeObj.GetComponent<MapNodeUI>();
                if(nodeUI != null)
                {
                    nodeUI.Setup(node);
                }
            }
        }

        foreach(var entry in nodePositions)
        {
            MapNode currentNode = entry.Key;
            Vector2 startPos = entry.Value;

            foreach(MapNode nextNode in currentNode.nextNodes)
            {
                if(nodePositions.TryGetValue(nextNode, out Vector2 endPos))
                {
                    CreateLineBetweenNodes(startPos, endPos);
                }
            }
        }

        if(scrollRect != null)
        {
            StartCoroutine(ScrollToBottomNextFrame());
        }
    }

    private void CreateLineBetweenNodes(Vector2 start, Vector2 end)
    {
        GameObject lineObj = new GameObject("MapLine", typeof(Image));
        lineObj.transform.SetParent(contentTransform, false);

        lineObj.transform.SetAsFirstSibling();

        Image img = lineObj.GetComponent<Image>();
        img.color = lineColor;

        RectTransform rect = lineObj.GetComponent<RectTransform>();

        Vector2 dir = (end - start).normalized;
        float distance = Vector2.Distance(start, end);

        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.sizeDelta = new Vector2(distance, lineThickness);
        rect.anchoredPosition = start + (end - start) * 0.5f;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        rect.localRotation = Quaternion.Euler(0, 0, angle);
    }

    private IEnumerator ScrollToBottomNextFrame()
    {
        Canvas.ForceUpdateCanvases();
        yield return null;
        scrollRect.verticalNormalizedPosition = 0f;
    }
}
