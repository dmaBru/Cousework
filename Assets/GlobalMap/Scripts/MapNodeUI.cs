using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class MapNodeUI : MonoBehaviour
{
    [Header("UI")]
    public Button button;
    public Image iconImage;
    public TextMeshProUGUI typeText;
    private MapNode nodeData;

    public void Setup(MapNode node)
    {
        nodeData = node;

        if (typeText != null)
            typeText.text = node.nodeType.ToString().Substring(0, 1);

        button.interactable = node.isAvailable && !node.isVisited;

        if (iconImage != null)
        {
            if (node.isVisited)
                iconImage.color = new Color(0.4f, 0.4f, 0.4f, 0.6f);
            else if (node.isAvailable)
                iconImage.color = Color.white;
            else
                iconImage.color = new Color(0.6f, 0.6f, 0.6f, 0.4f);
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(OnNodeClicked);
    }

    private void OnNodeClicked()
    {
        if (nodeData == null || !nodeData.isAvailable || nodeData.isVisited) return;

        if (nodeData.nodeType == NodeType.Battle || nodeData.nodeType == NodeType.Boss)
        {
            if (SquadManager.SelectedCount == 0)
            {
                Debug.LogWarning("[MapNodeUI] Нельзя начать бой без юнитов! Выберите бойцов в нижней панели.");
                return;
            }
            RunManager.CurrentNode = nodeData;
            SceneManager.LoadScene("BattleScene");
        }
        else
        {
            Debug.Log($"[MapNodeUI] Узел типа {nodeData.nodeType} пока не реализован.");
        }
    }
}
