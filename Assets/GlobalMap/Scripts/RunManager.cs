using System.Collections.Generic;
using UnityEngine;

public static class RunManager
{
    public static List<List<MapNode>> CurrentMapLayers;
    public static MapNode CurrentNode;

    public static int CurrentNodeIndex = 1;
    public static int Points = 10;
    public static bool HasActiveRun => CurrentMapLayers != null && CurrentMapLayers.Count > 0;

    #region Старт забега
    public static void StartNewRun(List<List<MapNode>> generatedLayers)
    {
        CurrentMapLayers = generatedLayers;
        CurrentNode = null;
        CurrentNodeIndex = 1;
        Points = 10;
    }
    #endregion

    #region Завершение узла при победе

    public static void CompleteCurrentNode()
    {
        if (CurrentNode == null) return;
        CurrentNode.isVisited = true;
        CurrentNode.isAvailable = false;
        if (CurrentMapLayers != null)
        {
            foreach (var layer in CurrentMapLayers)
            {
                foreach (var node in layer)
                {
                    node.isAvailable = false;
                }
            }
        }
        if (CurrentNode.nextNodes != null)
        {
            foreach (var next in CurrentNode.nextNodes)
            {
                if (next != null)
                {
                    next.isAvailable = true;
                }
            }
        }
        CurrentNodeIndex++;
    }

    #endregion

    #region Сброс забега при поражении

    public static void ResetRun()
    {
        CurrentMapLayers = null;
        CurrentNode = null;
        CurrentNodeIndex = 1;
        Points = 10;
        SquadManager.ArmyRoster.Clear();
        SquadManager.ArtifactInventory.Clear();
        SquadManager.HasInitializedRoster = false;
    }

    #endregion
}
