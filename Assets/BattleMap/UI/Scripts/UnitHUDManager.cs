using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UnityEngine.EventSystems.EventTrigger;

public class UnitHUDManager : MonoBehaviour
{
    public static UnitHUDManager Instance { get; private set; }

    [Header("Инидкатор хода")]
    public TextMeshProUGUI turnPhaseText;
    public TextMeshProUGUI roundNumberText;

    [Header("Панель статов")]
    public GameObject statsPanel;
    public TextMeshProUGUI unitNameText;
    public TextMeshProUGUI hpText;
    public TextMeshProUGUI armorText;
    public TextMeshProUGUI apText;

    [Header("Панель способностей")]
    public GameObject abilitiesPanel;
    public Transform abilityButtonsContainer;
    public GameObject abilityButtonPrefab;

    [Header("Окна окончания боя")]
    public GameObject victoryPanel;
    public TextMeshProUGUI victoryScoreText;
    public Button victoryButton;

    public GameObject defeatPanel;
    public Button defeatButton;

    [Header("Окно победы над боссом")]
    public GameObject bossVictoryPanel;
    public TextMeshProUGUI bossVictoryDescriptionText;
    public Button bossVictoryMainMenuButton;

    private struct AbilityButtonEntry
    {
        public Button button;
        public AbilityData ability;
        public TextMeshProUGUI label;
        public Image icon;
    }

    private List<AbilityButtonEntry> spawnedButtons = new List<AbilityButtonEntry>();
    private Unit currentSelectedUnit;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (FindFirstObjectByType<BattleUnitRosterUI>() == null)
        {
            gameObject.AddComponent<BattleUnitRosterUI>();
        }
    }

    private void Start()
    {
        HideHUD();

        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);
        if (bossVictoryPanel != null) bossVictoryPanel.SetActive(false);

        if (victoryButton != null)
        {
            victoryButton.onClick.RemoveAllListeners();
            victoryButton.onClick.AddListener(OnVictoryContinueClicked);
        }

        if (defeatButton != null)
        {
            defeatButton.onClick.RemoveAllListeners();
            defeatButton.onClick.AddListener(OnDefeatRestartClicked);
        }

        if (bossVictoryMainMenuButton != null)
        {
            bossVictoryMainMenuButton.onClick.RemoveAllListeners();
            bossVictoryMainMenuButton.onClick.AddListener(OnBossVictoryMainMenuClicked);
        }
    }

    public void UpdateTurnDisplay(GameTurnState state, int roundNumber)
    {
        if (state == GameTurnState.Deployment)
        {
            if (roundNumberText != null) roundNumberText.text = "ПОДГОТОВКА";
            if (turnPhaseText != null)
            {
                turnPhaseText.text = "ФАЗА РАССТАНОВКИ";
                turnPhaseText.color = new Color(0.3f, 0.75f, 1f);
            }
            UpdateStatsDisplay();
            return;
        }

        if (roundNumberText != null)
        {
            roundNumberText.text = $"РАУНД {roundNumber}";
        }
        if (turnPhaseText != null)
        {
            if (state == GameTurnState.PlayerTurn)
            {
                turnPhaseText.text = "ХОД ИГРОКА";
                turnPhaseText.color = new Color(0.2f, 0.9f, 0.3f);
            }
            else if (state == GameTurnState.EnemyTurn)
            {
                turnPhaseText.text = "ХОД ПРОТИВНИКА";
                turnPhaseText.color = new Color(0.95f, 0.3f, 0.2f);
            }
        }
        UpdateStatsDisplay();
    }

    public void ShowUnitHUD(Unit unit)
    {
        currentSelectedUnit = unit;
        if (statsPanel != null) statsPanel.SetActive(true);
        if (abilitiesPanel != null) abilitiesPanel.SetActive(true);

        UpdateStatsDisplay();
        RebuildAbilityButtons(unit);
    }

    public void HideHUD()
    {
        currentSelectedUnit = null;
        if (statsPanel != null) statsPanel.SetActive(false);
        if (abilitiesPanel != null) abilitiesPanel.SetActive(false);
        ClearAbilityButtons();
    }

    public void ShowAbilityAPPreview(AbilityData ability)
    {
        if (currentSelectedUnit == null || currentSelectedUnit.runtimeStats == null || ability == null) return;
        var stats = currentSelectedUnit.runtimeStats;
        int remAp = Mathf.Max(0, stats.currentAp - ability.apCost);
        if (apText != null)
        {
            apText.text = $"AP: {stats.currentAp} <color=#FFA726>-> {remAp} (-{ability.apCost} AP)</color> / {stats.ActionPoints.Value}";
        }
    }

    public void UpdateStatsDisplay()
    {
        if (currentSelectedUnit == null || currentSelectedUnit.runtimeStats == null) return;

        var stats = currentSelectedUnit.runtimeStats;

        if (unitNameText != null && currentSelectedUnit.blueprint != null)
        {
            unitNameText.text = currentSelectedUnit.blueprint.unitName;
        }

        if (hpText != null) hpText.text = $"HP: {stats.currentHp} / {stats.MaxHP.Value}";
        if (armorText != null) armorText.text = $"Armor: {stats.currentArmor}";
        if (apText != null) apText.text = $"AP: {stats.currentAp} / {stats.ActionPoints.Value}";

        bool isDeployment = TurnManager.Instance != null && TurnManager.Instance.currentState == GameTurnState.Deployment;
        foreach (var entry in spawnedButtons)
        {
            if (entry.button != null && entry.ability != null)
            {
                bool canAfford = !isDeployment && (stats.currentAp >= entry.ability.apCost);
                ApplyAbilityButtonState(entry.button, entry.label, entry.icon, entry.ability, canAfford);
            }
        }
    }

    private void RebuildAbilityButtons(Unit unit)
    {
        ClearAbilityButtons();
        var abilities = unit.GetAvailableAbilities();
        if (abilities == null || abilities.Count == 0) return;
        bool isDeployment = TurnManager.Instance != null && TurnManager.Instance.currentState == GameTurnState.Deployment;

        foreach (var ability in abilities)
        {
            if (abilityButtonPrefab != null && abilityButtonsContainer != null)
            {
                GameObject btnObj = Instantiate(abilityButtonPrefab, abilityButtonsContainer);
                bool hasIcon = ability.icon != null;
                Image iconImg = ConfigureAbilityIcon(btnObj, ability);

                // Настраиваем текстовую плашку с названием способности и стоимостью ОД
                TextMeshProUGUI btnText = btnObj.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    RectTransform textRt = btnText.GetComponent<RectTransform>();
                    textRt.anchorMin = hasIcon ? new Vector2(0.04f, 0.02f) : new Vector2(0.04f, 0.04f);
                    textRt.anchorMax = hasIcon ? new Vector2(0.96f, 0.34f) : new Vector2(0.96f, 0.96f);
                    textRt.offsetMin = Vector2.zero;
                    textRt.offsetMax = Vector2.zero;
                    btnText.alignment = TextAlignmentOptions.Center;
                    btnText.enableAutoSizing = hasIcon;
                    btnText.fontSizeMin = 8f;
                    btnText.fontSizeMax = 11f;
                    if (!hasIcon) btnText.fontSize = 12f;
                    btnText.fontStyle = FontStyles.Bold;
                    btnText.textWrappingMode = TextWrappingModes.Normal;
                }

                // Всплывающая подсказка с подробной информацией при наведении
                AbilityTooltipTrigger tooltipTrigger = btnObj.GetComponent<AbilityTooltipTrigger>();
                if (tooltipTrigger == null) tooltipTrigger = btnObj.AddComponent<AbilityTooltipTrigger>();
                tooltipTrigger.ability = ability;

                // Звук выбора способности при клике
                UIButtonSound btnSound = btnObj.GetComponent<UIButtonSound>();
                if (btnSound == null) btnSound = btnObj.AddComponent<UIButtonSound>();
                btnSound.soundType = ButtonSoundType.Ability;

                Button btn = btnObj.GetComponent<Button>();
                if (btn != null)
                {
                    AbilityData capturedAbility = ability;
                    bool canAfford = !isDeployment && (unit.runtimeStats.currentAp >= ability.apCost);
                    ApplyAbilityButtonState(btn, btnText, iconImg, capturedAbility, canAfford);
                    btn.onClick.AddListener(() =>
                    {
                        UnitSelectionController.Instance.SelectAbility(capturedAbility);
                    });
                    spawnedButtons.Add(new AbilityButtonEntry
                    {
                        button = btn,
                        ability = capturedAbility,
                        label = btnText,
                        icon = iconImg
                    });
                }
            }
        }
    }

    private Image ConfigureAbilityIcon(GameObject btnObj, AbilityData ability)
    {
        Transform existingIcon = btnObj.transform.Find("Icon");
        if (ability.icon == null)
        {
            if (existingIcon != null) existingIcon.gameObject.SetActive(false);
            return null;
        }

        GameObject iconGo;
        if (existingIcon != null)
        {
            iconGo = existingIcon.gameObject;
            iconGo.SetActive(true);
        }
        else
        {
            iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(btnObj.transform, false);
        }

        RectTransform iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.18f, 0.36f);
        iconRt.anchorMax = new Vector2(0.82f, 0.94f);
        iconRt.offsetMin = Vector2.zero;
        iconRt.offsetMax = Vector2.zero;

        Image iconImg = iconGo.GetComponent<Image>();
        if (iconImg == null) iconImg = iconGo.AddComponent<Image>();
        iconImg.sprite = ability.icon;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconImg.color = Color.white;
        return iconImg;
    }

    private void ApplyAbilityButtonState(Button btn, TextMeshProUGUI label, Image icon, AbilityData ability, bool canAfford)
    {
        if (btn != null)
            btn.interactable = canAfford;

        if (label != null && ability != null)
        {
            string apColor = canAfford ? "#8D5B00" : "#C62828";
            label.text = ability.icon != null
                ? $"{ability.abilityName}\n<size=9><color={apColor}>({ability.apCost} AP)</color></size>"
                : $"{ability.abilityName}\n<size=10><color={apColor}>({ability.apCost} AP)</color></size>";
        }

        if (icon != null)
            icon.color = canAfford ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.85f);
    }

    private void ClearAbilityButtons()
    {
        if (AbilityTooltip.Instance != null)
        {
            AbilityTooltip.Instance.Hide();
        }

        foreach (var entry in spawnedButtons)
        {
            if (entry.button != null) Destroy(entry.button.gameObject);
        }
        spawnedButtons.Clear();
    }

    public void ShowVictoryScreen(int scoreEarned)
    {
        HideHUD();
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            if (victoryScoreText != null)
            {
                int soulsEarned = TurnManager.Instance != null ? TurnManager.Instance.soulsEarnedThisBattle : 0;
                string soulsLine = soulsEarned > 0
                    ? $"\n<color=#4DD0E1>Собрано душ: +{soulsEarned}</color>"
                    : string.Empty;
                victoryScoreText.text = $"Битва выиграна!\nЗаработано очков: +{scoreEarned}{soulsLine}";
            }
        }
    }

    public void ShowBossVictoryScreen()
    {
        HideHUD();
        if (bossVictoryPanel != null)
        {
            bossVictoryPanel.SetActive(true);
            bossVictoryPanel.transform.SetAsLastSibling();
            if (bossVictoryDescriptionText != null)
            {
                int soulsEarned = TurnManager.Instance != null ? TurnManager.Instance.soulsEarnedThisBattle : 0;
                if (soulsEarned > 0 && !bossVictoryDescriptionText.text.Contains("душ"))
                {
                    bossVictoryDescriptionText.text += $"\n<color=#4DD0E1>Собрано душ за бой: +{soulsEarned}</color>";
                }
            }
        }
        else if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
    }

    public void ShowDefeatScreen()
    {
        HideHUD();
        if (defeatPanel != null)
        {
            defeatPanel.SetActive(true);
        }
    }

    private void OnVictoryContinueClicked()
    {
        RunManager.CompleteCurrentNode();
        if (Application.CanStreamedLevelBeLoaded("GlobalMapScene"))
        {
            SceneManager.LoadScene("GlobalMapScene");
        }
        else
        {
            Debug.LogWarning("GlobalMapScene не найдена в Build Settings!");
        }
    }

    private void OnBossVictoryMainMenuClicked()
    {
        Time.timeScale = 1f;
        RunManager.ResetRun();
        if (Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            SceneManager.LoadScene("MainMenu");
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }

    private void OnDefeatRestartClicked()
    {
        RunManager.ResetRun();
        if (Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            SceneManager.LoadScene("MainMenu");
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
