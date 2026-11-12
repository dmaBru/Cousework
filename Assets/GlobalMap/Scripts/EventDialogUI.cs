using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EventDialogUI : MonoBehaviour
{
    public static EventDialogUI Instance { get; private set; }

    private GameObject dialogRoot;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI descText;
    private TextMeshProUGUI effectText;
    private Transform buttonContainer;
    private List<GameObject> spawnedButtons = new List<GameObject>();

    private System.Action onCompleteCallback;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        BuildUI();
        Hide();
    }

    public void Show(GameEvent gameEvent, System.Action onComplete)
    {
        onCompleteCallback = onComplete;
        dialogRoot.SetActive(true);

        titleText.text = gameEvent.title;
        descText.text = gameEvent.description;
        effectText.text = $"<i>{gameEvent.effectText}</i>";

        // Очищаем старые кнопки
        foreach (var b in spawnedButtons)
        {
            if (b != null) Destroy(b);
        }
        spawnedButtons.Clear();

        // Создаем кнопки вариантов / реакций некроманта
        foreach (var choice in gameEvent.choices)
        {
            CreateChoiceButton(choice);
        }
    }

    public void Hide()
    {
        if (dialogRoot != null) dialogRoot.SetActive(false);
    }

    private void CreateChoiceButton(GameEventChoice choice)
    {
        GameObject btnObj = new GameObject("ChoiceBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnObj.transform.SetParent(buttonContainer, false);

        Image img = btnObj.GetComponent<Image>();
        img.color = new Color(0.18f, 0.23f, 0.3f, 0.96f);

        Button btn = btnObj.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.18f, 0.23f, 0.3f, 0.96f);
        colors.highlightedColor = new Color(0.28f, 0.38f, 0.52f, 1f);
        colors.pressedColor = new Color(0.12f, 0.15f, 0.2f, 1f);
        btn.colors = colors;

        // Текст кнопки
        GameObject textObj = new GameObject("BtnText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(btnObj.transform, false);

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        tmp.text = choice.buttonText;
        tmp.fontSize = 13.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.96f, 0.96f, 0.96f, 1f);
        tmp.enableWordWrapping = true;

        RectTransform textRt = textObj.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(16f, 6f);
        textRt.offsetMax = new Vector2(-16f, -6f);

        LayoutElement le = btnObj.GetComponent<LayoutElement>();
        le.preferredHeight = 52f;
        le.minHeight = 48f;
        le.flexibleWidth = 1f;

        btn.onClick.AddListener(() =>
        {
            choice.onChosen?.Invoke();
            Hide();
            onCompleteCallback?.Invoke();
        });

        spawnedButtons.Add(btnObj);
    }

    private void BuildUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // 1. Полноэкранное тёмное затенение
        dialogRoot = new GameObject("EventDialogOverlay", typeof(RectTransform), typeof(Image));
        dialogRoot.transform.SetParent(canvas.transform, false);

        Image overlayImg = dialogRoot.GetComponent<Image>();
        overlayImg.color = new Color(0f, 0f, 0f, 0.75f);

        RectTransform overlayRt = dialogRoot.GetComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;

        // 2. Внешняя декоративная бронзово-золотая рамка (684 x 504)
        GameObject borderObj = new GameObject("DialogBorder", typeof(RectTransform), typeof(Image));
        borderObj.transform.SetParent(dialogRoot.transform, false);

        Image borderImg = borderObj.GetComponent<Image>();
        borderImg.color = new Color(0.55f, 0.44f, 0.22f, 0.9f); // Бронзово-золотой кант

        RectTransform borderRt = borderObj.GetComponent<RectTransform>();
        borderRt.sizeDelta = new Vector2(684f, 504f);
        borderRt.anchoredPosition = Vector2.zero;

        // 3. Сама внутренняя тёмная панель диалога (680 x 500)
        GameObject panel = new GameObject("DialogPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(borderObj.transform, false);

        Image panelImg = panel.GetComponent<Image>();
        panelImg.color = new Color(0.1f, 0.12f, 0.16f, 0.98f); // Тёмный готический фон

        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.sizeDelta = new Vector2(680f, 500f);
        panelRt.anchoredPosition = Vector2.zero;

        // 4. Внутренний контейнер с вертикальным расположением элементов
        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
        content.transform.SetParent(panel.transform, false);

        RectTransform contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = Vector2.zero;
        contentRt.anchorMax = Vector2.one;
        contentRt.offsetMin = new Vector2(32f, 26f);
        contentRt.offsetMax = new Vector2(-32f, -26f);

        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 14f;
        vlg.childControlHeight = false;
        vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = true;

        // Название (Заголовок)
        GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        titleObj.transform.SetParent(content.transform, false);
        titleText = titleObj.GetComponent<TextMeshProUGUI>();
        titleText.fontSize = 23f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.84f, 0.32f, 1f); // Золотой
        titleObj.GetComponent<LayoutElement>().preferredHeight = 36f;

        // Художественное описание
        GameObject descObj = new GameObject("DescText", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        descObj.transform.SetParent(content.transform, false);
        descText = descObj.GetComponent<TextMeshProUGUI>();
        descText.fontSize = 15f;
        descText.color = new Color(0.9f, 0.92f, 0.96f, 1f);
        descText.alignment = TextAlignmentOptions.TopLeft;
        descText.enableWordWrapping = true;
        descObj.GetComponent<LayoutElement>().preferredHeight = 120f;

        // Эффект события (курсивом)
        GameObject effectObj = new GameObject("EffectText", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        effectObj.transform.SetParent(content.transform, false);
        effectText = effectObj.GetComponent<TextMeshProUGUI>();
        effectText.fontSize = 14.5f;
        effectText.color = new Color(0.45f, 0.88f, 0.95f, 1f); // Бирюзовый
        effectText.alignment = TextAlignmentOptions.Left;
        effectObj.GetComponent<LayoutElement>().preferredHeight = 38f;

        // Контейнер кнопок реакций
        GameObject buttonsObj = new GameObject("ButtonsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        buttonsObj.transform.SetParent(content.transform, false);
        buttonContainer = buttonsObj.transform;

        VerticalLayoutGroup btnVlg = buttonsObj.GetComponent<VerticalLayoutGroup>();
        btnVlg.spacing = 10f;
        btnVlg.childControlHeight = true;
        btnVlg.childControlWidth = true;
        btnVlg.childForceExpandHeight = false;
        btnVlg.childForceExpandWidth = true;
        buttonsObj.GetComponent<LayoutElement>().preferredHeight = 118f;
    }
}