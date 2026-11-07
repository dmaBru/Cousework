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

    [Header("Иконки типов узлов")]
    public Sprite battleIcon;
    public Sprite eventIcon;
    public Sprite merchantIcon;
    public Sprite bossIcon;

    [System.NonSerialized]
    private MapNode nodeData;

    private void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();
        if (iconImage == null)
            iconImage = GetComponent<Image>();
    }

    public void Setup(MapNode node)
    {
        nodeData = node;

        if (button == null)
            button = GetComponent<Button>();
        if (iconImage == null)
            iconImage = GetComponent<Image>();

        // Назначаем соответствующую иконку
        Sprite targetSprite = null;
        switch (node.nodeType)
        {
            case NodeType.Battle:
                targetSprite = battleIcon;
                break;
            case NodeType.Event:
                targetSprite = eventIcon;
                break;
            case NodeType.Merchant:
                targetSprite = merchantIcon;
                break;
            case NodeType.Boss:
                targetSprite = bossIcon;
                break;
        }

        if (iconImage != null && targetSprite != null)
        {
            iconImage.sprite = targetSprite;
            if (typeText != null)
                typeText.text = ""; // скрываем текст буквы, если установлена иконка
        }
        else if (typeText != null)
        {
            typeText.text = node.nodeType.ToString().Substring(0, 1);
        }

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
