using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleUnitRosterUI : MonoBehaviour
{
    public static BattleUnitRosterUI Instance { get; private set; }

    [Header("Настройки")]
    private GameObject rosterRoot;
    private Transform listContainer;
    private List<RosterCardItem> spawnedCards = new List<RosterCardItem>();

    private class RosterCardItem
    {
        public Unit unit;
        public GameObject cardObj;
        public Image borderImg;
        public Image iconImg;
        public TextMeshProUGUI nameTmp;
        public TextMeshProUGUI hpTmp;
        public Image hpFillImg;
        public TextMeshProUGUI apTmp;
        public Button btn;
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        BuildRosterUI();
    }

    private void Start()
    {
        RefreshRoster();
    }

    private void Update()
    {
        // Динамическое обновление полосок HP, AP и рамки выделения
        UpdateCardsState();
    }

    public void BuildRosterUI()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // Панель списка отряда слева экрана
        rosterRoot = new GameObject("UnitRosterPanel", typeof(RectTransform), typeof(Image));
        rosterRoot.transform.SetParent(canvas.transform, false);

        Image rootBg = rosterRoot.GetComponent<Image>();
        rootBg.color = new Color(0.08f, 0.1f, 0.14f, 0.85f);

        RectTransform rootRt = rosterRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0f, 0.3f);
        rootRt.anchorMax = new Vector2(0f, 0.85f);
        rootRt.pivot = new Vector2(0f, 0.5f);
        rootRt.anchoredPosition = new Vector2(12f, 0f);
        rootRt.sizeDelta = new Vector2(230f, 0f);

        // Заголовок панели
        GameObject headerObj = new GameObject("Header", typeof(RectTransform), typeof(TextMeshProUGUI));
        headerObj.transform.SetParent(rosterRoot.transform, false);
        TextMeshProUGUI headerTmp = headerObj.GetComponent<TextMeshProUGUI>();
        headerTmp.text = "БОЕВОЙ ОТРЯД";
        headerTmp.fontSize = 13f;
        headerTmp.fontStyle = FontStyles.Bold;
        headerTmp.alignment = TextAlignmentOptions.Center;
        headerTmp.color = new Color(0.9f, 0.85f, 0.65f, 1f);

        RectTransform headerRt = headerObj.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = new Vector2(0f, -8f);
        headerRt.sizeDelta = new Vector2(-16f, 22f);

        // Контейнер карточек
        GameObject listObj = new GameObject("ListContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
        listObj.transform.SetParent(rosterRoot.transform, false);
        listContainer = listObj.transform;

        RectTransform listRt = listObj.GetComponent<RectTransform>();
        listRt.anchorMin = Vector2.zero;
        listRt.anchorMax = Vector2.one;
        listRt.offsetMin = new Vector2(8f, 8f);
        listRt.offsetMax = new Vector2(-8f, -34f);

        VerticalLayoutGroup vlg = listObj.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
    }

    public void RefreshRoster()
    {
        if (listContainer == null) return;

        foreach (var item in spawnedCards)
        {
            if (item != null && item.cardObj != null) Destroy(item.cardObj);
        }
        spawnedCards.Clear();

        Unit[] allUnits = FindObjectsByType<Unit>(FindObjectsSortMode.None);
        List<Unit> playerUnits = new List<Unit>();
        foreach (var u in allUnits)
        {
            if (u != null && u.team == UnitTeam.Player && !u.isDead)
            {
                playerUnits.Add(u);
            }
        }

        // Сортировка: Некромант первый, затем остальные
        playerUnits.Sort((a, b) =>
        {
            bool aIsNecro = a.blueprint != null && a.blueprint.unitName.Contains("Некромант");
            bool bIsNecro = b.blueprint != null && b.blueprint.unitName.Contains("Некромант");
            if (aIsNecro && !bIsNecro) return -1;
            if (!aIsNecro && bIsNecro) return 1;
            return 0;
        });

        foreach (var unit in playerUnits)
        {
            CreateRosterCard(unit);
        }
    }

    private void CreateRosterCard(Unit unit)
    {
        GameObject cardObj = new GameObject($"Card_{unit.name}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        cardObj.transform.SetParent(listContainer, false);

        Image borderImg = cardObj.GetComponent<Image>();
        borderImg.color = new Color(0.25f, 0.32f, 0.42f, 0.9f);

        LayoutElement le = cardObj.GetComponent<LayoutElement>();
        le.preferredHeight = 54f;
        le.minHeight = 54f;

        Button btn = cardObj.GetComponent<Button>();

        // Внутренний фон
        GameObject innerObj = new GameObject("InnerBg", typeof(RectTransform), typeof(Image));
        innerObj.transform.SetParent(cardObj.transform, false);
        Image innerImg = innerObj.GetComponent<Image>();
        innerImg.color = new Color(0.12f, 0.15f, 0.2f, 0.95f);
        innerImg.raycastTarget = false;

        RectTransform innerRt = innerObj.GetComponent<RectTransform>();
        innerRt.anchorMin = Vector2.zero;
        innerRt.anchorMax = Vector2.one;
        innerRt.offsetMin = new Vector2(2f, 2f);
        innerRt.offsetMax = new Vector2(-2f, -2f);

        // Иконка юнита слева
        GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(innerObj.transform, false);
        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        if (unit.blueprint != null && unit.blueprint.icon != null)
        {
            iconImg.sprite = unit.blueprint.icon;
            iconImg.color = Color.white;
        }
        else
        {
            iconImg.color = new Color(0.3f, 0.4f, 0.5f, 1f);
        }

        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(5f, 0f);
        iconRt.sizeDelta = new Vector2(44f, 44f);

        // Имя юнита
        GameObject nameObj = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
        nameObj.transform.SetParent(innerObj.transform, false);
        TextMeshProUGUI nameTmp = nameObj.GetComponent<TextMeshProUGUI>();
        nameTmp.text = unit.blueprint != null ? unit.blueprint.unitName : "Боец";
        nameTmp.fontSize = 12f;
        nameTmp.fontStyle = FontStyles.Bold;
        nameTmp.color = Color.white;
        nameTmp.raycastTarget = false;

        RectTransform nameRt = nameObj.GetComponent<RectTransform>();
        nameRt.anchorMin = new Vector2(0f, 1f);
        nameRt.anchorMax = new Vector2(1f, 1f);
        nameRt.pivot = new Vector2(0f, 1f);
        nameRt.anchoredPosition = new Vector2(54f, -4f);
        nameRt.sizeDelta = new Vector2(-96f, 18f);

        // AP бейдж справа
        GameObject apObj = new GameObject("AP", typeof(RectTransform), typeof(TextMeshProUGUI));
        apObj.transform.SetParent(innerObj.transform, false);
        TextMeshProUGUI apTmp = apObj.GetComponent<TextMeshProUGUI>();
        apTmp.fontSize = 11.5f;
        apTmp.fontStyle = FontStyles.Bold;
        apTmp.alignment = TextAlignmentOptions.Right;
        apTmp.color = new Color(1f, 0.85f, 0.35f, 1f);
        apTmp.raycastTarget = false;

        RectTransform apRt = apObj.GetComponent<RectTransform>();
        apRt.anchorMin = new Vector2(1f, 1f);
        apRt.anchorMax = new Vector2(1f, 1f);
        apRt.pivot = new Vector2(1f, 1f);
        apRt.anchoredPosition = new Vector2(-6f, -4f);
        apRt.sizeDelta = new Vector2(40f, 18f);

        // Полоска здоровья (фон)
        GameObject hpBarBg = new GameObject("HpBg", typeof(RectTransform), typeof(Image));
        hpBarBg.transform.SetParent(innerObj.transform, false);
        Image hpBgImg = hpBarBg.GetComponent<Image>();
        hpBgImg.color = new Color(0.18f, 0.2f, 0.24f, 1f);
        hpBgImg.raycastTarget = false;

        RectTransform hpBgRt = hpBarBg.GetComponent<RectTransform>();
        hpBgRt.anchorMin = new Vector2(0f, 0f);
        hpBgRt.anchorMax = new Vector2(1f, 0f);
        hpBgRt.pivot = new Vector2(0f, 0f);
        hpBgRt.anchoredPosition = new Vector2(54f, 8f);
        hpBgRt.sizeDelta = new Vector2(-60f, 16f);

        // Полоска здоровья (заполнение)
        GameObject hpFill = new GameObject("HpFill", typeof(RectTransform), typeof(Image));
        hpFill.transform.SetParent(hpBarBg.transform, false);
        Image hpFillImg = hpFill.GetComponent<Image>();
        hpFillImg.color = new Color(0.2f, 0.78f, 0.35f, 1f);
        hpFillImg.type = Image.Type.Filled;
        hpFillImg.fillMethod = Image.FillMethod.Horizontal;
        hpFillImg.raycastTarget = false;

        RectTransform hpFillRt = hpFill.GetComponent<RectTransform>();
        hpFillRt.anchorMin = Vector2.zero;
        hpFillRt.anchorMax = Vector2.one;
        hpFillRt.offsetMin = Vector2.zero;
        hpFillRt.offsetMax = Vector2.zero;

        // Текст HP / Броня
        GameObject hpTextObj = new GameObject("HpText", typeof(RectTransform), typeof(TextMeshProUGUI));
        hpTextObj.transform.SetParent(hpBarBg.transform, false);
        TextMeshProUGUI hpTmp = hpTextObj.GetComponent<TextMeshProUGUI>();
        hpTmp.fontSize = 10f;
        hpTmp.alignment = TextAlignmentOptions.Center;
        hpTmp.color = Color.white;
        hpTmp.raycastTarget = false;

        RectTransform hpTextRt = hpTextObj.GetComponent<RectTransform>();
        hpTextRt.anchorMin = Vector2.zero;
        hpTextRt.anchorMax = Vector2.one;
        hpTextRt.offsetMin = Vector2.zero;
        hpTextRt.offsetMax = Vector2.zero;

        // Клик по карточке: фокус камеры и выбор юнита!
        UIButtonSound btnSound = btn.GetComponent<UIButtonSound>();
        if (btnSound == null) btnSound = btn.gameObject.AddComponent<UIButtonSound>();
        btnSound.soundType = ButtonSoundType.None; // Звук выбора воспроизводится в SelectUnit

        btn.onClick.AddListener(() =>
        {
            if (unit != null && !unit.isDead)
            {
                if (UnitSelectionController.Instance != null)
                {
                    UnitSelectionController.Instance.SelectUnit(unit);
                }
                if (RTSCameraController.Instance != null)
                {
                    RTSCameraController.Instance.FocusOn(unit.transform.position);
                }
            }
        });

        spawnedCards.Add(new RosterCardItem
        {
            unit = unit,
            cardObj = cardObj,
            borderImg = borderImg,
            iconImg = iconImg,
            nameTmp = nameTmp,
            hpTmp = hpTmp,
            hpFillImg = hpFillImg,
            apTmp = apTmp,
            btn = btn
        });
    }

    private void UpdateCardsState()
    {
        bool needRebuild = false;

        // Проверяем изменение количества живых союзников (например, при воскрешении врага в союзника)
        int currentAlivePlayerCount = 0;
        if (TurnManager.Instance != null && TurnManager.Instance.allUnits != null)
        {
            foreach (var u in TurnManager.Instance.allUnits)
            {
                if (u != null && u.team == UnitTeam.Player && !u.isDead) currentAlivePlayerCount++;
            }
        }
        else
        {
            Unit[] allUnits = FindObjectsByType<Unit>(FindObjectsSortMode.None);
            foreach (var u in allUnits)
            {
                if (u != null && u.team == UnitTeam.Player && !u.isDead) currentAlivePlayerCount++;
            }
        }

        if (currentAlivePlayerCount != spawnedCards.Count)
        {
            needRebuild = true;
        }

        Unit currentSelected = UnitSelectionController.Instance != null 
            ? UnitSelectionController.Instance.SelectedUnit 
            : null;

        for (int i = 0; i < spawnedCards.Count; i++)
        {
            var item = spawnedCards[i];
            if (item == null || item.unit == null || item.unit.isDead)
            {
                needRebuild = true;
                break;
            }

            // Обновление выделения
            bool isSelected = (item.unit == currentSelected);
            item.borderImg.color = isSelected 
                ? new Color(1f, 0.85f, 0.25f, 1f)    // Яркая золотая рамка выбранного
                : new Color(0.25f, 0.32f, 0.42f, 0.8f);

            // Обновление здоровья и брони
            if (item.unit.runtimeStats != null)
            {
                int hp = item.unit.runtimeStats.currentHp;
                int maxHp = Mathf.RoundToInt(item.unit.runtimeStats.MaxHP.Value);
                int armor = item.unit.runtimeStats.currentArmor;

                item.hpFillImg.fillAmount = maxHp > 0 ? (float)hp / maxHp : 0f;
                item.hpTmp.text = armor > 0 ? $"{hp}/{maxHp} (Бр: {armor})" : $"{hp}/{maxHp}";

                int ap = item.unit.runtimeStats.currentAp;
                item.apTmp.text = $"{ap} AP";
            }
        }

        if (needRebuild)
        {
            RefreshRoster();
        }
    }
}
