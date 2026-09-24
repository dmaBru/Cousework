using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

        button.interactable = node.isAvailable;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(OnNodeClicked);
    }

    private void OnNodeClicked()
    {
        Debug.Log($"Узел {nodeData.id} типа {nodeData.nodeType}");
    }
}
