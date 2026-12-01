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
    [Tooltip("Материал обесцвечивания для недоступных и посещённых узлов")]
    public Material grayscaleMaterial;

    [Header("Иконки типов узлов")]
    public Sprite battleIcon;
    public Sprite eventIcon;
    public Sprite merchantIcon;
    public Sprite bossIcon;

    #region
    [Header("Тестирование")]
    [Tooltip("Если включено, нажатие на узел битвы сразу засчитывает победу без загрузки сцены боя")]
    public bool skipBattleNodes = false;
    public MapNode NodeData => nodeData;

    #endregion

    [System.NonSerialized]
    private MapNode nodeData;
    [System.NonSerialized]
    private Material runtimeGrayscaleFallback;

    private void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();
        if (iconImage == null)
            iconImage = GetComponent<Image>();
        EnsureOpaqueDisabledButtonColor();
    }

    private void OnDestroy()
    {
        if (runtimeGrayscaleFallback != null)
        {
            Destroy(runtimeGrayscaleFallback);
            runtimeGrayscaleFallback = null;
        }
    }

    public void Setup(MapNode node)
    {
        nodeData = node;

        if (button == null)
            button = GetComponent<Button>();
        if (iconImage == null)
            iconImage = GetComponent<Image>();
        EnsureOpaqueDisabledButtonColor();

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
                typeText.text = "";
        }
        else if (typeText != null)
        {
            typeText.text = node.nodeType.ToString().Substring(0, 1);
        }

        bool isCurrent = (RunManager.CurrentNode == node && !node.isVisited);
        if (button != null)
            button.interactable = node.isAvailable && !node.isVisited;

        if (iconImage != null)
        {
            Material grayMat = ResolveGrayscaleMaterial();
            if (isCurrent)
            {
                iconImage.material = null;
                iconImage.color = new Color(0.3f, 1f, 0.5f, 1f);
                transform.localScale = Vector3.one * 1.25f;
            }
            else if (node.isVisited)
            {
                iconImage.material = grayMat;
                iconImage.color = new Color(0.35f, 0.35f, 0.35f, 1f);
                transform.localScale = Vector3.one;
            }
            else if (node.isAvailable)
            {
                iconImage.material = null;
                iconImage.color = Color.white;
                transform.localScale = Vector3.one;
            }
            else
            {
                iconImage.material = grayMat;
                iconImage.color = new Color(0.6f, 0.6f, 0.6f, 1f);
                transform.localScale = Vector3.one;
            }
        }

        if (button != null)
        {
            UIButtonSound btnSound = button.GetComponent<UIButtonSound>();
            if (btnSound == null) btnSound = button.gameObject.AddComponent<UIButtonSound>();
            btnSound.soundType = ButtonSoundType.None; // Звук выбора узла воспроизводится в OnNodeClicked
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnNodeClicked);
        }
    }

    private void EnsureOpaqueDisabledButtonColor()
    {
        if (button == null) return;
        ColorBlock colors = button.colors;
        if (colors.disabledColor != Color.white)
        {
            colors.disabledColor = Color.white;
            button.colors = colors;
        }
    }

    private Material ResolveGrayscaleMaterial()
    {
        if (grayscaleMaterial != null) return grayscaleMaterial;
        if (runtimeGrayscaleFallback == null)
        {
            Shader shader = Shader.Find("Custom/UI_Grayscale");
            if (shader != null)
                runtimeGrayscaleFallback = new Material(shader);
        }
        return runtimeGrayscaleFallback;
    }

    private void OnNodeClicked()
    {
        if (nodeData == null || !nodeData.isAvailable || nodeData.isVisited) return;

        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.PlayNodeSelect();
        }

        RunManager.CurrentNode = nodeData;

        if (RunManager.CurrentMapLayers != null)
        {
            foreach (var layer in RunManager.CurrentMapLayers)
            {
                if (layer.Contains(nodeData))
                {
                    foreach (var otherNode in layer)
                    {
                        if (otherNode != nodeData)
                        {
                            otherNode.isAvailable = false;
                        }
                    }
                    break;
                }
            }
        }
        // Обновляем визуал карты: узел сразу подсвечивается как текущая позиция игрока
        if (GlobalMapView.Instance != null)
        {
            GlobalMapView.Instance.RefreshNodeVisuals();
        }
        if (nodeData.nodeType == NodeType.Battle || nodeData.nodeType == NodeType.Boss)
        {
            // ВРЕМЕННЫЙ ПРОПУСК ДЛЯ ТЕСТОВ (узел Босса не пропускается)
            bool skipViaGlobal = GlobalMapView.Instance != null && GlobalMapView.Instance.skipBattleNodesExceptBoss;
            if ((skipBattleNodes || skipViaGlobal) && nodeData.nodeType != NodeType.Boss)
            {
                Debug.Log($"[MapNodeUI] Битва {nodeData.nodeType} пропущена (Debug). Узел засчитан!");
                RunManager.Points += 15;
                RunManager.CompleteCurrentNode();
                if (GlobalMapView.Instance != null)
                {
                    GlobalMapView.Instance.RefreshNodeVisuals();
                }
                return;
            }
            if (SquadManager.SelectedCount == 0 && SquadManager.ArmyRoster.Count > 0)
            {
                Debug.LogWarning("[MapNodeUI] Нельзя начать бой без выбранных бойцов! Выберите бойцов в нижней панели.");
                return;
            }
            SceneManager.LoadScene("BattleScene");
        }
        else if (nodeData.nodeType == NodeType.Event)
        {
            if (EventManager.Instance != null)
            {
                EventManager.Instance.TriggerRandomEvent(nodeData);
            }
        }
        else if (nodeData.nodeType == NodeType.Merchant)
        {
            MerchantShopUI.Instance.OpenShop(nodeData);
        }
    }
}
