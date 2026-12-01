using UnityEngine;
using System.Collections.Generic;
using TMPro;

[System.Serializable]
public class SquadUnit
{
    public string uid;
    public UnitBlueprint blueprint;
    public bool isSelectedForBattle;
    public SquadUnit(UnitBlueprint bp, bool isSelected = false)
    {
        uid = System.Guid.NewGuid().ToString();
        blueprint = bp;
        isSelectedForBattle = isSelected;
    }
}

public class SquadManager : MonoBehaviour
{
    public static SquadManager Instance { get; private set; }

    [Header("Начальный тестовый ростер")]
    public List<UnitBlueprint> defaultStartingUnits = new List<UnitBlueprint>();

    [Header("UI Ссылки")]
    public TextMeshProUGUI squadCountText;
    public Transform unitsContainer;
    public GameObject unitCardPrefab;

    public static List<SquadUnit> ArmyRoster = new List<SquadUnit>();
    public static bool HasInitializedRoster = false;
    public const int MaxBattleMinions = 5;

    public static int SelectedCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < ArmyRoster.Count; i++)
            {
                if (ArmyRoster[i] != null && ArmyRoster[i].isSelectedForBattle)
                    count++;
            }
            return count;
        }
    }

    public static List<SquadUnit> SelectedSquadUnits
    {
        get
        {
            var list = new List<SquadUnit>();
            foreach (var u in ArmyRoster)
            {
                if (u != null && u.isSelectedForBattle && u.blueprint != null)
                {
                    list.Add(u);
                }
            }
            return list;
        }
    }

    public static List<UnitBlueprint> SelectedForBattle
    {
        get
        {
            var list = new List<UnitBlueprint>();
            foreach (var u in ArmyRoster)
            {
                if (u != null && u.isSelectedForBattle && u.blueprint != null)
                {
                    list.Add(u.blueprint);
                }
            }
            return list;
        }
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        InitRosterIfEmpty();
        RefreshSquadUI();
    }

    private void InitRosterIfEmpty()
    {
        if (!HasInitializedRoster && ArmyRoster.Count == 0 && defaultStartingUnits.Count > 0)
        {
            HasInitializedRoster = true;
            for (int i = 0; i < defaultStartingUnits.Count; i++)
            {
                if (defaultStartingUnits[i] != null)
                {
                    bool selectByDefault = (i < 2);
                    ArmyRoster.Add(new SquadUnit(defaultStartingUnits[i], selectByDefault));
                }
            }
        }
    }

    public void RefreshSquadUI()
    {
        if (squadCountText != null)
        {
            squadCountText.text = $"Боевой отряд: {SelectedForBattle.Count} / {MaxBattleMinions} миньонов";
        }
        if (unitsContainer == null || unitCardPrefab == null) return;

        foreach (Transform child in unitsContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (var unit in ArmyRoster)
        {
            if (unit == null) continue;
            GameObject cardObj = Instantiate(unitCardPrefab, unitsContainer);
            SquadUnitCardUI cardUI = cardObj.GetComponent<SquadUnitCardUI>();
            cardObj.SetActive(true);
            if (cardUI != null)
            {
                SquadUnit capturedUnit = unit;
                cardUI.Setup(capturedUnit, () => ToggleUnitSelection(capturedUnit));
            }
        }
    }

    public void ToggleUnitSelection(SquadUnit unit)
    {
        if (unit == null) return;

        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.PlayUnitSelect();
        }

        if (unit.isSelectedForBattle)
        {
            unit.isSelectedForBattle = false;
        }
        else
        {
            // Берем в бой, если не превышен лимит 5
            if (SelectedCount < MaxBattleMinions)
            {
                unit.isSelectedForBattle = true;
            }
            else
            {
                Debug.Log($"Достигнут максимум: в боевой отряд можно взять не более {MaxBattleMinions} миньонов!");
            }
        }
        RefreshSquadUI();
    }
}
