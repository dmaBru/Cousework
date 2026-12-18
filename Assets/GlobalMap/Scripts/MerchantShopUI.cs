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

[System.Serializable]
public class ShopArtifactOffer
{
    public ArtifactData artifact;
    public int price;
    public bool isPurchased;
}

[System.Serializable]
public class ShopCardUI
{
    public GameObject cardRoot;
    public Image iconImage;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI statsText;
    public TextMeshProUGUI priceText;
    public Button buyButton;
    public Image buyButtonImage;
    public TextMeshProUGUI buyButtonText;
}

[System.Serializable]
public class ShopArtifactCardUI
{
    public GameObject cardRoot;
    public Image iconImage;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI effectsText;
    public TextMeshProUGUI priceText;
    public Button buyButton;
    public Image buyButtonImage;
    public TextMeshProUGUI buyButtonText;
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
                instance = FindFirstObjectByType<MerchantShopUI>(FindObjectsInactive.Include);
            }
            return instance;
        }
    }

    [Header("Ссылки на элементы UI сцены")]
    public GameObject shopRoot;
    public TextMeshProUGUI pointsText;
    public Button exitButton;

    [Header("Слоты карточек бойцов на сцене (3 шт)")]
    public List<ShopCardUI> cardSlots = new List<ShopCardUI>();

    [Header("Слоты артефактов на сцене (до 4 шт)")]
    public List<ShopArtifactCardUI> artifactSlots = new List<ShopArtifactCardUI>();
    public GameObject emptyArtifactsHintObject;

    private MapNode currentMerchantNode;
    private List<ShopItemOffer> currentOffers = new List<ShopItemOffer>();
    private List<ShopArtifactOffer> currentArtifactOffers = new List<ShopArtifactOffer>();

    private void Awake()
    {
        if (instance == null) instance = this;

        if (exitButton != null)
        {
            exitButton.onClick.RemoveAllListeners();
            exitButton.onClick.AddListener(OnExitClicked);
        }
    }

    public void OpenShop(MapNode node)
    {
        currentMerchantNode = node;
        if (shopRoot != null) shopRoot.SetActive(true);
        PrepareOffers();
        RefreshShopUI();
    }

    public void Hide()
    {
        if (shopRoot != null) shopRoot.SetActive(false);
        currentMerchantNode = null;
    }

    private void OnExitClicked()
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
                
                // Цены по ТЗ: Лучник - 40, Мечник - 35, Копейщик - 30
                int price = 30;
                string cName = (bp.classData != null && !string.IsNullOrEmpty(bp.classData.className)) 
                    ? bp.classData.className 
                    : bp.unitName;

                if (!string.IsNullOrEmpty(cName))
                {
                    if (cName.Contains("Лучник")) price = 40;
                    else if (cName.Contains("Мечник")) price = 35;
                    else if (cName.Contains("Копейщик")) price = 30;
                }

                currentOffers.Add(new ShopItemOffer { blueprint = bp, price = price });
            }
        }

        PrepareArtifactOffers();
    }

    private void PrepareArtifactOffers()
    {
        currentArtifactOffers.Clear();
        List<ArtifactData> unlocked = MetaProgressionManager.GetUnlockedArtifacts();
        if (unlocked == null || unlocked.Count == 0) return;

        // Перемешиваем открытые артефакты для случайного ассортимента Торговца
        for (int i = unlocked.Count - 1; i > 0; i--)
        {
            int rnd = Random.Range(0, i + 1);
            ArtifactData tmp = unlocked[i];
            unlocked[i] = unlocked[rnd];
            unlocked[rnd] = tmp;
        }

        int maxSlots = artifactSlots != null && artifactSlots.Count > 0 ? artifactSlots.Count : 4;
        int offerCount = Mathf.Min(maxSlots, unlocked.Count);
        for (int i = 0; i < offerCount; i++)
        {
            ArtifactData art = unlocked[i];
            if (art == null) continue;
            currentArtifactOffers.Add(new ShopArtifactOffer
            {
                artifact = art,
                price = art.merchantPointPrice,
                isPurchased = false
            });
        }
    }

    public void RefreshShopUI()
    {
        if (pointsText != null)
        {
            pointsText.text = $"Очки: <color=#FFD54F>{RunManager.Points}</color>";
        }

        for (int i = 0; i < cardSlots.Count; i++)
        {
            var slot = cardSlots[i];
            if (slot == null || slot.cardRoot == null) continue;

            if (i < currentOffers.Count)
            {
                slot.cardRoot.SetActive(true);
                SetupCard(slot, currentOffers[i]);
            }
            else
            {
                slot.cardRoot.SetActive(false);
            }
        }

        RefreshArtifactShelfUI();
    }

    private void RefreshArtifactShelfUI()
    {
        bool hasOffers = currentArtifactOffers != null && currentArtifactOffers.Count > 0;
        if (emptyArtifactsHintObject != null)
        {
            emptyArtifactsHintObject.SetActive(!hasOffers);
        }

        if (artifactSlots == null) return;
        for (int i = 0; i < artifactSlots.Count; i++)
        {
            var slot = artifactSlots[i];
            if (slot == null || slot.cardRoot == null) continue;

            if (hasOffers && i < currentArtifactOffers.Count)
            {
                slot.cardRoot.SetActive(true);
                SetupArtifactCard(slot, currentArtifactOffers[i]);
            }
            else
            {
                slot.cardRoot.SetActive(false);
            }
        }
    }

    private void SetupArtifactCard(ShopArtifactCardUI slot, ShopArtifactOffer offer)
    {
        if (slot == null || offer == null || offer.artifact == null) return;

        ArtifactData art = offer.artifact;
        int price = offer.price;

        if (slot.iconImage != null)
        {
            slot.iconImage.preserveAspect = true;
            slot.iconImage.sprite = art.icon;
            slot.iconImage.color = art.icon != null ? Color.white : new Color(0.25f, 0.3f, 0.4f, 0.8f);
        }

        if (slot.nameText != null)
        {
            slot.nameText.text = art.artifactName;
            slot.nameText.color = art.rarity == ArtifactRarity.Powerful
                ? new Color(1f, 0.85f, 0.35f)
                : new Color(0.88f, 0.85f, 1f);
        }

        if (slot.effectsText != null)
        {
            slot.effectsText.text = art.GetFormattedEffectsRichText();
        }

        if (slot.priceText != null)
        {
            slot.priceText.text = offer.isPurchased
                ? "<color=#81C784>Куплено</color>"
                : $"Цена: <color=#FFD54F><b>{price}</b></color> очк.";
        }

        bool canAfford = !offer.isPurchased && RunManager.Points >= price;
        if (slot.buyButton != null)
        {
            slot.buyButton.interactable = canAfford;
            slot.buyButton.onClick.RemoveAllListeners();
            slot.buyButton.onClick.AddListener(() =>
            {
                if (!offer.isPurchased && RunManager.Points >= price)
                {
                    RunManager.Points -= price;
                    offer.isPurchased = true;
                    SquadManager.AddArtifactToInventory(art);
                    if (GameAudioManager.Instance != null)
                    {
                        GameAudioManager.Instance.PlayButtonClick();
                    }
                    RefreshShopUI();
                }
            });
        }

        if (slot.buyButtonImage != null)
        {
            if (offer.isPurchased)
                slot.buyButtonImage.color = new Color(0.16f, 0.25f, 0.18f, 0.65f);
            else if (canAfford)
                slot.buyButtonImage.color = new Color(0.45f, 0.30f, 0.65f, 1f);
            else
                slot.buyButtonImage.color = new Color(0.24f, 0.27f, 0.32f, 0.6f);
        }

        if (slot.buyButtonText != null)
        {
            if (offer.isPurchased)
            {
                slot.buyButtonText.text = "В сумке";
                slot.buyButtonText.color = new Color(0.65f, 0.9f, 0.7f, 0.9f);
            }
            else if (canAfford)
            {
                slot.buyButtonText.text = "Купить";
                slot.buyButtonText.color = Color.white;
            }
            else
            {
                slot.buyButtonText.text = "Мало очков";
                slot.buyButtonText.color = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            }
        }
    }

    private void SetupCard(ShopCardUI slot, ShopItemOffer offer)
    {
        UnitBlueprint bp = offer.blueprint;
        int price = offer.price;

        if (slot.iconImage != null)
        {
            slot.iconImage.preserveAspect = true;
            if (bp != null && bp.icon != null)
            {
                slot.iconImage.sprite = bp.icon;
                slot.iconImage.color = Color.white;
            }
            else
            {
                slot.iconImage.color = new Color(0.25f, 0.3f, 0.4f, 0.8f);
            }
        }

        if (slot.nameText != null)
        {
            slot.nameText.text = bp != null ? bp.unitName : "Боец";
        }

        if (slot.statsText != null)
        {
            if (bp != null)
            {
                var rts = bp.CreateRuntimeStatus();
                int hp = Mathf.RoundToInt(rts.MaxHP.Value);
                int armor = Mathf.RoundToInt(rts.Armor.Value);
                int minD = Mathf.RoundToInt(rts.MinDamage.Value);
                int maxD = Mathf.RoundToInt(rts.MaxDamage.Value);
                slot.statsText.text = $"Здоровье: <b>{hp}</b>\nБроня: <b>{armor}</b>\nУрон: <b>{minD}-{maxD}</b>";
            }
        }

        if (slot.priceText != null)
        {
            slot.priceText.text = $"Цена: <color=#FFD54F><b>{price}</b></color> очков";
        }

        bool canAfford = RunManager.Points >= price;
        if (slot.buyButton != null)
        {
            slot.buyButton.interactable = canAfford;
            slot.buyButton.onClick.RemoveAllListeners();
            slot.buyButton.onClick.AddListener(() =>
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
        }

        if (slot.buyButtonImage != null)
        {
            slot.buyButtonImage.color = canAfford 
                ? new Color(0.18f, 0.52f, 0.26f, 1f) 
                : new Color(0.24f, 0.27f, 0.32f, 0.6f);
        }

        if (slot.buyButtonText != null)
        {
            slot.buyButtonText.text = canAfford ? "Нанять бойца" : "Не хватает очков";
            slot.buyButtonText.color = canAfford ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.7f);
        }
    }
}
