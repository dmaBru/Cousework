using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Лёгкая всплывающая подсказка для артефактов и улучшенных миньонов на глобальной карте.
/// </summary>
public class GlobalMapTooltip : MonoBehaviour
{
    private static GlobalMapTooltip instance;
    public static GlobalMapTooltip Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<GlobalMapTooltip>(FindObjectsInactive.Include);
                if (instance == null)
                {
                    Canvas canvas = FindFirstObjectByType<Canvas>();
                    if (canvas != null)
                    {
                        var go = new GameObject("GlobalMapTooltipManager");
                        go.transform.SetParent(canvas.transform, false);
                        instance = go.AddComponent<GlobalMapTooltip>();
                    }
                }
            }
            return instance;
        }
    }

    private GameObject panelObj;
    private RectTransform panelRect;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI bodyText;
    private Canvas parentCanvas;

    private void Awake()
    {
        if (instance == null) instance = this;
        else if (instance != this)
        {
            Destroy(gameObject);
            return;
        }

        EnsureCreated();
        Hide();
    }

    public void Show(string title, string body, Vector3 screenPos)
    {
        EnsureCreated();
        if (panelObj == null) return;

        titleText.text = title;
        bodyText.text = body;

        panelObj.SetActive(true);
        panelObj.transform.SetAsLastSibling();
        LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);

        Vector2 size = panelRect.sizeDelta;
        float halfW = size.x * 0.5f;
        float posX = Mathf.Clamp(screenPos.x, halfW + 16f, Screen.width - halfW - 16f);
        float posY = Mathf.Clamp(screenPos.y + 42f, 20f, Screen.height - size.y - 20f);
        panelRect.position = new Vector3(posX, posY, 0f);
    }

    public void Hide()
    {
        if (panelObj != null) panelObj.SetActive(false);
    }

    private void EnsureCreated()
    {
        if (panelObj != null) return;

        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null) parentCanvas = FindFirstObjectByType<Canvas>();
        if (parentCanvas == null) return;

        panelObj = new GameObject("GlobalMapTooltipPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        panelObj.transform.SetParent(parentCanvas.transform, false);

        panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.sizeDelta = new Vector2(320f, 120f);

        Image bg = panelObj.GetComponent<Image>();
        bg.color = new Color(0.07f, 0.08f, 0.12f, 0.96f);
        bg.raycastTarget = false;

        Outline outline = panelObj.GetComponent<Outline>();
        outline.effectColor = new Color(0.85f, 0.7f, 0.35f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        VerticalLayoutGroup vlg = panelObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(14, 14, 10, 10);
        vlg.spacing = 6f;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter fitter = panelObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(panelObj.transform, false);
        titleText = titleGo.GetComponent<TextMeshProUGUI>();
        titleText.fontSize = 18;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = new Color(1f, 0.86f, 0.42f);
        titleText.raycastTarget = false;
        titleText.textWrappingMode = TextWrappingModes.Normal;

        GameObject bodyGo = new GameObject("Body", typeof(RectTransform), typeof(TextMeshProUGUI));
        bodyGo.transform.SetParent(panelObj.transform, false);
        bodyText = bodyGo.GetComponent<TextMeshProUGUI>();
        bodyText.fontSize = 15;
        bodyText.color = new Color(0.92f, 0.93f, 0.96f);
        bodyText.raycastTarget = false;
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        panelObj.SetActive(false);
    }
}
