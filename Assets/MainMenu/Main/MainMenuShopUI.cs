using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Контроллер окна магазина «Алтарь Душ» в Главном меню.
/// Позволяет открывать за Души новые заклинания Некроманта и артефакты для Торговца.
/// </summary>
public class MainMenuShopUI : MonoBehaviour
{
    public enum ShopTab
    {
        Spells = 0,
        Artifacts = 1
    }

    [Header("Основные ссылки")]
    public GameObject shopPanelRoot;
    public TextMeshProUGUI soulsBalanceText;
    public Image soulsIconImage;
    public Button closeButton;

    [Header("Вкладки")]
    public Button spellsTabButton;
    public Image spellsTabImage;
    public Button artifactsTabButton;
    public Image artifactsTabImage;

    [Header("Список карточек")]
    public Transform cardsContainer;
    public TMP_FontAsset fontAsset;

    private ShopTab currentTab = ShopTab.Spells;
    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    private void Awake()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseShop);
        }

        if (spellsTabButton != null)
        {
            spellsTabButton.onClick.RemoveAllListeners();
            spellsTabButton.onClick.AddListener(() => SelectTab(ShopTab.Spells));
        }

        if (artifactsTabButton != null)
        {
            artifactsTabButton.onClick.RemoveAllListeners();
            artifactsTabButton.onClick.AddListener(() => SelectTab(ShopTab.Artifacts));
        }
    }

    private void OnEnable()
    {
        MetaProgressionManager.OnSoulsChanged += HandleSoulsChanged;
        MetaProgressionManager.OnUnlocksChanged += RefreshUI;
        RefreshUI();
    }

    private void OnDisable()
    {
        MetaProgressionManager.OnSoulsChanged -= HandleSoulsChanged;
        MetaProgressionManager.OnUnlocksChanged -= RefreshUI;
    }

    public void OpenShop()
    {
        GameObject target = shopPanelRoot != null ? shopPanelRoot : gameObject;
        target.SetActive(true);
        target.transform.SetAsLastSibling();
        RefreshUI();
    }

    public void CloseShop()
    {
        GameObject target = shopPanelRoot != null ? shopPanelRoot : gameObject;
        target.SetActive(false);
    }

    public void SelectTab(ShopTab tab)
    {
        currentTab = tab;
        RefreshUI();
    }

    private void HandleSoulsChanged(int _)
    {
        RefreshHeaderOnly();
    }

    private void RefreshHeaderOnly()
    {
        var catalog = MetaProgressionCatalog.Load();
        if (soulsIconImage != null && catalog != null && catalog.soulIcon != null)
        {
            soulsIconImage.sprite = catalog.soulIcon;
            soulsIconImage.preserveAspect = true;
        }

        if (soulsBalanceText != null)
        {
            soulsBalanceText.text = $"Души: <color=#4DD0E1>{MetaProgressionManager.Souls}</color>";
        }
    }

    public void RefreshUI()
    {
        RefreshHeaderOnly();
        UpdateTabVisuals();
        RebuildCards();
    }

    private void UpdateTabVisuals()
    {
        Color activeTabColor = new Color(0.72f, 0.56f, 0.16f, 1f);
        Color inactiveTabColor = new Color(0.18f, 0.21f, 0.28f, 0.95f);

        if (spellsTabImage != null)
            spellsTabImage.color = currentTab == ShopTab.Spells ? activeTabColor : inactiveTabColor;

        if (artifactsTabImage != null)
            artifactsTabImage.color = currentTab == ShopTab.Artifacts ? activeTabColor : inactiveTabColor;
    }

    private void RebuildCards()
    {
        if (cardsContainer == null) return;

        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null) Destroy(spawnedCards[i]);
        }
        spawnedCards.Clear();

        var catalog = MetaProgressionCatalog.Load();
        if (catalog == null) return;

        if (currentTab == ShopTab.Spells)
        {
            if (catalog.unlockableSpells != null)
            {
                foreach (var entry in catalog.unlockableSpells)
                {
                    if (entry != null && entry.ability != null)
                    {
                        CreateSpellCard(entry);
                    }
                }
            }
        }
        else
        {
            if (catalog.unlockableArtifacts != null)
            {
                foreach (var artifact in catalog.unlockableArtifacts)
                {
                    if (artifact != null)
                    {
                        CreateArtifactCard(artifact);
                    }
                }
            }
        }

        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.RefreshSceneButtonSounds();
        }
    }

    private void CreateSpellCard(SpellShopEntry entry)
    {
        AbilityData ab = entry.ability;
        bool isUnlocked = MetaProgressionManager.IsSpellUnlocked(entry.GetUniqueId());
        bool canAfford = !isUnlocked && MetaProgressionManager.Souls >= entry.soulPrice;

        string subtitle = "Заклинание Некроманта";
        string body = !string.IsNullOrEmpty(entry.shopSummary)
            ? $"<color=#FFD54F>{entry.shopSummary}</color>\n<color=#B0BEC5>{ab.description}</color>"
            : $"<color=#FFD54F>{ab.apCost} ОД | Дальн. {ab.range}</color>\n<color=#B0BEC5>{ab.description}</color>";

        BuildCardObject(
            title: ab.abilityName,
            subtitle: subtitle,
            subtitleColor: new Color(0.76f, 0.56f, 1f),
            icon: ab.icon,
            bodyText: body,
            soulPrice: entry.soulPrice,
            isUnlocked: isUnlocked,
            canAfford: canAfford,
            isGoldBorder: false,
            onBuyClicked: () =>
            {
                if (MetaProgressionManager.TryUnlockSpell(entry))
                {
                    GameAudioManager.Instance?.PlayAbilitySelect();
                    RefreshUI();
                }
            }
        );
    }

    private void CreateArtifactCard(ArtifactData artifact)
    {
        bool isUnlocked = MetaProgressionManager.IsArtifactUnlocked(artifact);
        bool canAfford = !isUnlocked && MetaProgressionManager.Souls >= artifact.soulPrice;
        bool isPowerful = artifact.rarity == ArtifactRarity.Powerful;

        string rarityLabel = isPowerful ? "Мощный артефакт (Торговец)" : "Обычный артефакт (Торговец)";
        Color rarityColor = isPowerful ? new Color(1f, 0.84f, 0.28f) : new Color(0.68f, 0.82f, 1f);

        string body = $"{artifact.GetFormattedEffectsRichText()}\n" +
                      $"<color=#90A4AE><size=14>У Торговца: {artifact.merchantPointPrice} очк. | {artifact.description}</size></color>";

        BuildCardObject(
            title: artifact.artifactName,
            subtitle: rarityLabel,
            subtitleColor: rarityColor,
            icon: artifact.icon,
            bodyText: body,
            soulPrice: artifact.soulPrice,
            isUnlocked: isUnlocked,
            canAfford: canAfford,
            isGoldBorder: isPowerful,
            onBuyClicked: () =>
            {
                if (MetaProgressionManager.TryUnlockArtifact(artifact))
                {
                    GameAudioManager.Instance?.PlayAbilitySelect();
                    RefreshUI();
                }
            }
        );
    }

    private void BuildCardObject(
        string title,
        string subtitle,
        Color subtitleColor,
        Sprite icon,
        string bodyText,
        int soulPrice,
        bool isUnlocked,
        bool canAfford,
        bool isGoldBorder,
        System.Action onBuyClicked)
    {
        var cardGo = new GameObject("ShopCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        cardGo.transform.SetParent(cardsContainer, false);
        spawnedCards.Add(cardGo);

        var cardBg = cardGo.GetComponent<Image>();
        cardBg.color = isUnlocked
            ? new Color(0.11f, 0.17f, 0.14f, 0.96f)
            : new Color(0.12f, 0.14f, 0.19f, 0.96f);

        var ol = cardGo.GetComponent<Outline>();
        if (isUnlocked)
            ol.effectColor = new Color(0.28f, 0.85f, 0.45f, 0.85f);
        else if (isGoldBorder)
            ol.effectColor = new Color(0.95f, 0.76f, 0.25f, 0.85f);
        else
            ol.effectColor = new Color(0.45f, 0.48f, 0.65f, 0.65f);
        ol.effectDistance = new Vector2(2f, -2f);

        // Верхняя строка: Иконка 64x64 + Заголовок + Подзаголовок
        var iconFrame = new GameObject("IconFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconFrame.transform.SetParent(cardGo.transform, false);
        var ifRt = iconFrame.GetComponent<RectTransform>();
        ifRt.anchorMin = new Vector2(0f, 1f);
        ifRt.anchorMax = new Vector2(0f, 1f);
        ifRt.pivot = new Vector2(0f, 1f);
        ifRt.anchoredPosition = new Vector2(14f, -14f);
        ifRt.sizeDelta = new Vector2(64f, 64f);
        iconFrame.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.12f, 0.95f);

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconGo.transform.SetParent(iconFrame.transform, false);
        var icRt = iconGo.GetComponent<RectTransform>();
        icRt.anchorMin = Vector2.zero;
        icRt.anchorMax = Vector2.one;
        icRt.offsetMin = new Vector2(6f, 6f);
        icRt.offsetMax = new Vector2(-6f, -6f);
        var iconImg = iconGo.GetComponent<Image>();
        iconImg.sprite = icon;
        iconImg.preserveAspect = true;
        iconImg.enabled = icon != null;

        var titleGo = CreateTMP("Title", cardGo.transform, title, 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.TopLeft);
        var tRt = titleGo.rectTransform;
        tRt.anchorMin = new Vector2(0f, 1f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.pivot = new Vector2(0f, 1f);
        tRt.anchoredPosition = new Vector2(88f, -14f);
        tRt.sizeDelta = new Vector2(-100f, 26f);

        var subGo = CreateTMP("Subtitle", cardGo.transform, subtitle, 13.5f, FontStyles.Normal, subtitleColor, TextAlignmentOptions.TopLeft);
        var sRt = subGo.rectTransform;
        sRt.anchorMin = new Vector2(0f, 1f);
        sRt.anchorMax = new Vector2(1f, 1f);
        sRt.pivot = new Vector2(0f, 1f);
        sRt.anchoredPosition = new Vector2(88f, -44f);
        sRt.sizeDelta = new Vector2(-100f, 24f);

        // Тело описания
        var bodyTmp = CreateTMP("Body", cardGo.transform, bodyText, 14f, FontStyles.Normal, new Color(0.92f, 0.93f, 0.96f), TextAlignmentOptions.TopLeft);
        var bRt = bodyTmp.rectTransform;
        bRt.anchorMin = new Vector2(0f, 0f);
        bRt.anchorMax = new Vector2(1f, 1f);
        bRt.offsetMin = new Vector2(14f, 56f);
        bRt.offsetMax = new Vector2(-14f, -84f);
        bodyTmp.textWrappingMode = TextWrappingModes.Normal;

        // Кнопка покупки
        var btnGo = new GameObject("BuyButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(cardGo.transform, false);
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0f, 0f);
        btnRt.anchorMax = new Vector2(1f, 0f);
        btnRt.pivot = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, 12f);
        btnRt.sizeDelta = new Vector2(-28f, 38f);

        var btnImg = btnGo.GetComponent<Image>();
        var btn = btnGo.GetComponent<Button>();
        btn.interactable = canAfford;

        string btnLabel;
        Color btnTextColor;
        if (isUnlocked)
        {
            btnImg.color = new Color(0.16f, 0.42f, 0.24f, 0.85f);
            btnLabel = "Открыто";
            btnTextColor = new Color(0.75f, 1f, 0.8f);
        }
        else if (canAfford)
        {
            btnImg.color = new Color(0.74f, 0.56f, 0.14f, 1f);
            btnLabel = $"Открыть за {soulPrice} Душ";
            btnTextColor = new Color(0.08f, 0.08f, 0.1f);
            btn.onClick.AddListener(() => onBuyClicked?.Invoke());
        }
        else
        {
            btnImg.color = new Color(0.22f, 0.24f, 0.30f, 0.7f);
            btnLabel = $"Нужно {soulPrice} Душ";
            btnTextColor = new Color(0.62f, 0.64f, 0.7f);
        }

        var btnTmp = CreateTMP("Label", btnGo.transform, btnLabel, 16f, FontStyles.Bold, btnTextColor, TextAlignmentOptions.Center);
        var blRt = btnTmp.rectTransform;
        blRt.anchorMin = Vector2.zero;
        blRt.anchorMax = Vector2.one;
        blRt.offsetMin = Vector2.zero;
        blRt.offsetMax = Vector2.zero;
    }

    private TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) tmp.font = fontAsset;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }
}
