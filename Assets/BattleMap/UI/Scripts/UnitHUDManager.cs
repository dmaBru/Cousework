using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

public class UnitHUDManager : MonoBehaviour
{
    public static UnitHUDManager Instance { get; private set; }

    [Header("Панель статов")]
    public GameObject statsPanel;
    public TextMeshProUGUI hpText;
    public TextMeshProUGUI armorText;
    public TextMeshProUGUI apText;

    [Header("Панель способностей")]
    public GameObject abilitiesPanel;
    public Transform abilityButtonsContainer;
    public GameObject abilityButtonPrefab;

    private List<GameObject> spawnedButtons = new List<GameObject>();
    private Unit currentSelectedUnit;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        HideHUD();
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

    public void UpdateStatsDisplay()
    {
        if (currentSelectedUnit == null || currentSelectedUnit.runtimeStats == null) return;

        var stats = currentSelectedUnit.runtimeStats;
        if (hpText != null) hpText.text = $"HP: {stats.currentHp} / {stats.MaxHP.Value}";
        if (armorText != null) armorText.text = $"Armor: {stats.currentArmor}";
        if (apText != null) apText.text = $"AP: {stats.currentAp} / {stats.ActionPoints.Value}";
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
                spawnedButtons.Add(btnObj);

                // текст кнопки
                TextMeshProUGUI btnText = btnObj.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null) btnText.text = $"{ability.abilityName} ({ability.apCost} AP)";

                // Привязка клика по кнопке способности
                Button btn = btnObj.GetComponent<Button>();
                if (btn != null)
                {
                    AbilityData capturedAbility = ability;
                    btn.onClick.AddListener(() => {
                        UnitSelectionController.Instance.SelectAbility(capturedAbility);
                    });
                }
            }
        }
    }

    private void ClearAbilityButtons()
    {
        foreach (var btn in spawnedButtons)
        {
            if (btn != null) Destroy(btn);
        }
        spawnedButtons.Clear();
    }
}
