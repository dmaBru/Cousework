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

    private struct AbilityButtonEntry
    {
        public Button button;
        public AbilityData ability;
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

        foreach (var entry in spawnedButtons)
        {
            if (entry.button != null && entry.ability != null)
            {
                entry.button.interactable = stats.currentAp >= entry.ability.apCost;
            }
        }
    }

    private void RebuildAbilityButtons(Unit unit)
    {
        ClearAbilityButtons();
        if (unit.blueprint.classData == null || unit.blueprint.classData.classAbilities == null) return;
        foreach (var ability in unit.blueprint.classData.classAbilities)
        {
            if (abilityButtonPrefab != null && abilityButtonsContainer != null)
            {
                GameObject btnObj = Instantiate(abilityButtonPrefab, abilityButtonsContainer);
                TextMeshProUGUI btnText = btnObj.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    bool canAfford = unit.runtimeStats.currentAp >= ability.apCost;
                    string apColor = canAfford ? "#FFD54F" : "#EF5350";
                    btnText.text = $"{ability.abilityName}  [ <color={apColor}>{ability.apCost} AP</color> ]";
                }
                Button btn = btnObj.GetComponent<Button>();
                if (btn != null)
                {
                    AbilityData capturedAbility = ability;
                    btn.interactable = unit.runtimeStats.currentAp >= ability.apCost;
                    btn.onClick.AddListener(() =>
                    {
                        UnitSelectionController.Instance.SelectAbility(capturedAbility);
                    });
                    spawnedButtons.Add(new AbilityButtonEntry { button = btn, ability = capturedAbility });
                }
            }
        }
    }

    private void ClearAbilityButtons()
    {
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
                victoryScoreText.text = $"Битва выиграна!\nЗаработано очков душ: +{scoreEarned}";
            }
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
