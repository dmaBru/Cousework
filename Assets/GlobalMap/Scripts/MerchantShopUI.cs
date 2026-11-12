using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class ShopItemOffer
{
    public UnitBlueprint blueprint;
    public int price;
}

public class MerchantShopUI : MonoBehaviour
{
    private static MerchantShopUI instance;
    public static MerchantShopUI Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<MerchantShopUI>();
                if (instance == null)
                {
                    GameObject go = new GameObject("MerchantShopUI");
                    instance = go.AddComponent<MerchantShopUI>();
                }
            }
            return instance;
        }
    }

    private Canvas canvas;
    private GameObject shopRoot;
    private TextMeshProUGUI pointsText;
    private Transform cardsContainer;
    private MapNode currentMerchantNode;
    private List<ShopItemOffer> currentOffers = new List<ShopItemOffer>();
    private List<Button> buyButtons = new List<Button>();
    private List<TextMeshProUGUI> buyButtonTexts = new List<TextMeshProUGUI>();

    private void Awake()
    {
        if (instance == null) instance = this;
        BuildUI();
        Hide();
    }

    public void OpenShop(MapNode node)
    {
        currentMerchantNode = node;
        shopRoot.SetActive(true);
        PrepareOffers();
        RefreshShopUI();
    }

    public void Hide()
    {
        if (shopRoot != null) shopRoot.SetActive(false);
        currentMerchantNode = null;
    }

    private void PrepareOffers()
    {
        currentOffers.Clear();
        List<UnitBlueprint> pool = new List<UnitBlueprint>();
        if (SquadManager.Instance != null && SquadManager.Instance.defaultStartingUnits.Count > 0)
        {
            pool = SquadManager.Instance.defaultStartingUnits;
        }

        if (pool.Count > 0)
        {
            foreach (var bp in pool)
            {
                if (bp == null) continue;
                int price = 20;
                if (bp.classData != null && bp.classData.className.Contains("Лучник"))
                    price = 25;

                currentOffers.Add(new ShopItemOffer { blueprint = bp, price = price });
            }
        }
    }

    public void RefreshShopUI()
    {
        if (pointsText != null)
        {
            // Без символа черепа
            pointsText.text = $"Очки: <color=#FFD54F>{RunManager.Points}</color>";
        }

        foreach (Transform child in cardsContainer)
        {
            Destroy(child.gameObject);
        }

        buyButtons.Clear();
        buyButtonTexts.Clear();

        for (int i = 0; i < currentOffers.Count; i++)
        {
            CreateUnitCard(currentOffers[i]);
        }
    }

    private void CreateUnitCard(ShopItemOffer offer)
    {
        UnitBlueprint bp = offer.blueprint;
        int price = offer.price;

        // Внешняя рамка карточки (360 x 620)
        GameObject card = new GameObject("UnitCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(cardsContainer, false);
        Image cardBorderImg = card.GetComponent<Image>();
        cardBorderImg.color = new Color(0.32f, 0.38f, 0.48f, 0.6f);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.sizeDelta = new Vector2(360f, 620f);

        // Внутренний фон карточки
        GameObject innerCard = new GameObject("CardBg", typeof(RectTransform), typeof(Image));
        innerCard.transform.SetParent(card.transform, false);
        Image innerImg = innerCard.GetComponent<Image>();
        innerImg.color = new Color(0.12f, 0.15f, 0.20f, 0.98f);
        RectTransform innerRt = innerCard.GetComponent<RectTransform>();
        innerRt.anchorMin = Vector2.zero;
        innerRt.anchorMax = Vector2.one;
        innerRt.offsetMin = new Vector2(2f, 2f);
        innerRt.offsetMax = new Vector2(-2f, -2f);

        // Контейнер с вертикальной компоновкой
        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
        content.transform.SetParent(innerCard.transform, false);
        RectTransform contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = Vector2.zero;
        contentRt.anchorMax = Vector2.one;
        contentRt.offsetMin = new Vector2(16f, 16f);
        contentRt.offsetMax = new Vector2(-16f, -16f);

        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 10f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // 1. Крупная рамка для портрета (высота 310 px)
        GameObject iconFrame = new GameObject("IconFrame", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        iconFrame.transform.SetParent(content.transform, false);
        Image frameImg = iconFrame.GetComponent<Image>();
        frameImg.color = new Color(0.07f, 0.08f, 0.11f, 1f);

        LayoutElement frameLe = iconFrame.GetComponent<LayoutElement>();
        frameLe.preferredHeight = 310f;
        frameLe.minHeight = 310f;
        RectTransform frameRt = iconFrame.GetComponent<RectTransform>();
        frameRt.sizeDelta = new Vector2(0f, 310f);

        // Иконка внутри рамки с сохранением естественных пропорций
        GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(iconFrame.transform, false);
        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.preserveAspect = true;

        if (bp != null && bp.icon != null)
        {
            iconImg.sprite = bp.icon;
            iconImg.color = Color.white;
        }
        else
        {
            iconImg.color = new Color(0.25f, 0.3f, 0.4f, 0.8f);
        }

        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = Vector2.zero;
        iconRt.anchorMax = Vector2.one;
        iconRt.offsetMin = new Vector2(6f, 6f);
        iconRt.offsetMax = new Vector2(-6f, -6f);

        // 2. Название юнита
        GameObject nameObj = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        nameObj.transform.SetParent(content.transform, false);
        TextMeshProUGUI nameTmp = nameObj.GetComponent<TextMeshProUGUI>();
        nameTmp.text = bp != null ? bp.unitName : "Боец";
        nameTmp.fontSize = 20f;
        nameTmp.fontStyle = FontStyles.Bold;
        nameTmp.alignment = TextAlignmentOptions.Center;
        nameTmp.color = Color.white;

        LayoutElement nameLe = nameObj.GetComponent<LayoutElement>();
        nameLe.preferredHeight = 30f;
        nameLe.minHeight = 30f;

        // 3. Характеристики без эмодзи (чистый текст)
        GameObject statsObj = new GameObject("Stats", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        statsObj.transform.SetParent(content.transform, false);
        TextMeshProUGUI statsTmp = statsObj.GetComponent<TextMeshProUGUI>();
        statsTmp.fontSize = 14.5f;
        statsTmp.alignment = TextAlignmentOptions.Center;
        statsTmp.color = new Color(0.82f, 0.88f, 0.95f, 1f);

        if (bp != null)
        {
            var rts = bp.CreateRuntimeStatus();
            int hp = Mathf.RoundToInt(rts.MaxHP.Value);
            int armor = Mathf.RoundToInt(rts.Armor.Value);
            int minD = Mathf.RoundToInt(rts.MinDamage.Value);
            int maxD = Mathf.RoundToInt(rts.MaxDamage.Value);
            statsTmp.text = $"Здоровье: <b>{hp}</b>\nБроня: <b>{armor}</b>\nУрон: <b>{minD}-{maxD}</b>";
        }
        LayoutElement statsLe = statsObj.GetComponent<LayoutElement>();
        statsLe.preferredHeight = 72f;
        statsLe.minHeight = 72f;

        // 4. Стоимость
        GameObject priceObj = new GameObject("Price", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        priceObj.transform.SetParent(content.transform, false);
        TextMeshProUGUI priceTmp = priceObj.GetComponent<TextMeshProUGUI>();
        priceTmp.text = $"Цена: <color=#FFD54F><b>{price}</b></color> очков";
        priceTmp.fontSize = 17f;
        priceTmp.fontStyle = FontStyles.Bold;
        priceTmp.alignment = TextAlignmentOptions.Center;
        priceTmp.color = Color.white;

        LayoutElement priceLe = priceObj.GetComponent<LayoutElement>();
        priceLe.preferredHeight = 28f;
        priceLe.minHeight = 28f;

        // 5. Кнопка покупки
        GameObject btnObj = new GameObject("BuyBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnObj.transform.SetParent(content.transform, false);
        Image btnImg = btnObj.GetComponent<Image>();
        Button btn = btnObj.GetComponent<Button>();

        bool canAfford = RunManager.Points >= price;
        btn.interactable = canAfford;
        btnImg.color = canAfford ? new Color(0.18f, 0.52f, 0.26f, 1f) : new Color(0.24f, 0.27f, 0.32f, 0.6f);

        GameObject btnTextObj = new GameObject("BtnText", typeof(RectTransform), typeof(TextMeshProUGUI));
        btnTextObj.transform.SetParent(btnObj.transform, false);
        TextMeshProUGUI btnTmp = btnTextObj.GetComponent<TextMeshProUGUI>();
        btnTmp.fontSize = 15f;
        btnTmp.fontStyle = FontStyles.Bold;
        btnTmp.alignment = TextAlignmentOptions.Center;
        btnTmp.color = canAfford ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.7f);
        btnTmp.text = canAfford ? "Нанять бойца" : "Не хватает очков";

        RectTransform btnTextRt = btnTextObj.GetComponent<RectTransform>();
        btnTextRt.anchorMin = Vector2.zero;
        btnTextRt.anchorMax = Vector2.one;

        LayoutElement btnLe = btnObj.GetComponent<LayoutElement>();
        btnLe.preferredHeight = 48f;
        btnLe.minHeight = 48f;

        btn.onClick.AddListener(() =>
        {
            if (RunManager.Points >= price && bp != null)
            {
                RunManager.Points -= price;
                SquadManager.ArmyRoster.Add(new SquadUnit(bp, isSelected: false));
                Debug.Log($"[Shop] Куплен {bp.unitName} за {price} очков! Остаток: {RunManager.Points}");

                if (SquadManager.Instance != null)
                {
                    SquadManager.Instance.RefreshSquadUI();
                }

                RefreshShopUI();
            }
        });

        buyButtons.Add(btn);
        buyButtonTexts.Add(btnTmp);
    }

    private void BuildUI()
    {
        canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // 1. Полноэкранный затемняющий оверлей
        shopRoot = new GameObject("MerchantShopOverlay", typeof(RectTransform), typeof(Image));
        shopRoot.transform.SetParent(canvas.transform, false);
        Image overlayImg = shopRoot.GetComponent<Image>();
        overlayImg.color = new Color(0f, 0f, 0f, 0.82f);

        RectTransform overlayRt = shopRoot.GetComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;

        // 2. Внешняя золотая рамка (1340 x 924)
        GameObject panelFrame = new GameObject("ShopBorder", typeof(RectTransform), typeof(Image));
        panelFrame.transform.SetParent(shopRoot.transform, false);
        Image frameImg = panelFrame.GetComponent<Image>();
        frameImg.color = new Color(0.65f, 0.52f, 0.25f, 0.55f);
        RectTransform frameRt = panelFrame.GetComponent<RectTransform>();
        frameRt.sizeDelta = new Vector2(1340f, 924f);
        frameRt.anchoredPosition = Vector2.zero;

        // 3. Главное окно лавки (1336 x 920)
        GameObject panel = new GameObject("ShopPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(panelFrame.transform, false);
        Image panelImg = panel.GetComponent<Image>();
        panelImg.color = new Color(0.09f, 0.11f, 0.15f, 0.98f);
        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = new Vector2(2f, 2f);
        panelRt.offsetMax = new Vector2(-2f, -2f);

        // 4. Заголовок слева сверху
        GameObject titleObj = new GameObject("ShopTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(panel.transform, false);
        TextMeshProUGUI titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
        titleTmp.text = "Лавка Тёмного Торговца";
        titleTmp.fontSize = 26f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.color = new Color(1f, 0.84f, 0.32f, 1f);
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchoredPosition = new Vector2(-360f, 410f);
        titleRt.sizeDelta = new Vector2(500f, 42f);

        // 5. Очки справа сверху
        GameObject pointsObj = new GameObject("ShopPoints", typeof(RectTransform), typeof(TextMeshProUGUI));
        pointsObj.transform.SetParent(panel.transform, false);
        pointsText = pointsObj.GetComponent<TextMeshProUGUI>();
        pointsText.fontSize = 23f;
        pointsText.fontStyle = FontStyles.Bold;
        pointsText.alignment = TextAlignmentOptions.Right;
        pointsText.color = Color.white;
        RectTransform pointsRt = pointsObj.GetComponent<RectTransform>();
        pointsRt.anchoredPosition = new Vector2(360f, 410f);
        pointsRt.sizeDelta = new Vector2(400f, 42f);

        // 6. Контейнер 3 карточек бойцов по центру
        GameObject cardsObj = new GameObject("CardsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        cardsObj.transform.SetParent(panel.transform, false);
        cardsContainer = cardsObj.transform;

        HorizontalLayoutGroup hlg = cardsObj.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 30f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlHeight = false;
        hlg.childControlWidth = false;

        RectTransform cardsRt = cardsObj.GetComponent<RectTransform>();
        cardsRt.sizeDelta = new Vector2(1220f, 640f);
        cardsRt.anchoredPosition = new Vector2(0f, 20f);

        // 7. Кнопка «Покинуть лавку» снизу по центру
        GameObject exitObj = new GameObject("ExitBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        exitObj.transform.SetParent(panel.transform, false);
        Image exitImg = exitObj.GetComponent<Image>();
        exitImg.color = new Color(0.22f, 0.26f, 0.35f, 0.95f);
        Button exitBtn = exitObj.GetComponent<Button>();

        RectTransform exitRt = exitObj.GetComponent<RectTransform>();
        exitRt.sizeDelta = new Vector2(300f, 52f);
        exitRt.anchoredPosition = new Vector2(0f, -400f);

        GameObject exitTextObj = new GameObject("ExitText", typeof(RectTransform), typeof(TextMeshProUGUI));
        exitTextObj.transform.SetParent(exitObj.transform, false);
        TextMeshProUGUI exitTmp = exitTextObj.GetComponent<TextMeshProUGUI>();
        exitTmp.text = "Покинуть лавку";
        exitTmp.fontSize = 16f;
        exitTmp.fontStyle = FontStyles.Bold;
        exitTmp.alignment = TextAlignmentOptions.Center;
        exitTmp.color = Color.white;

        RectTransform exitTextRt = exitTextObj.GetComponent<RectTransform>();
        exitTextRt.anchorMin = Vector2.zero;
        exitTextRt.anchorMax = Vector2.one;

        // ПРАВИЛЬНЫЙ ВЫХОД: сначала завершаем узел и открываем следующие пути, затем прячем лавку!
        exitBtn.onClick.AddListener(() =>
        {
            if (currentMerchantNode != null)
            {
                RunManager.CurrentNode = currentMerchantNode;
                RunManager.CompleteCurrentNode();

                if (GlobalMapView.Instance != null)
                {
                    GlobalMapView.Instance.RefreshNodeVisuals();
                }
            }
            Hide();
        });
    }
}