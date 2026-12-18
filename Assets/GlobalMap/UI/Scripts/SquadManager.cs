using UnityEngine;
using System.Collections.Generic;
using TMPro;

[System.Serializable]
public class SquadUnit
{
    public string uid;
    public UnitBlueprint blueprint;
    public bool isSelectedForBattle;
    public List<ArtifactData> equippedArtifacts = new List<ArtifactData>();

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
    public static List<ArtifactData> ArtifactInventory = new List<ArtifactData>();
    public static bool HasInitializedRoster = false;
    public const int MaxBattleMinions = 3;
    public const int MaxArtifactsPerUnit = 3;

    public static event System.Action OnArtifactInventoryChanged;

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

    public static SquadUnit FindSquadUnitByUid(string uid)
    {
        if (string.IsNullOrEmpty(uid)) return null;
        for (int i = 0; i < ArmyRoster.Count; i++)
        {
            if (ArmyRoster[i] != null && ArmyRoster[i].uid == uid)
                return ArmyRoster[i];
        }
        return null;
    }

    public void SetCardsDragHighlight(bool isDragging)
    {
        if (unitsContainer == null) return;
        foreach (Transform child in unitsContainer)
        {
            var card = child.GetComponent<SquadUnitCardUI>();
            if (card != null)
            {
                card.SetDragHighlight(isDragging);
            }
        }
    }

    public static void AddArtifactToInventory(ArtifactData artifact)
    {
        if (artifact == null) return;
        ArtifactInventory.Add(artifact);
        OnArtifactInventoryChanged?.Invoke();
    }

    public static bool TryApplyArtifactToUnit(int inventoryIndex, SquadUnit targetUnit)
    {
        if (targetUnit == null || inventoryIndex < 0 || inventoryIndex >= ArtifactInventory.Count)
            return false;

        ArtifactData artifact = ArtifactInventory[inventoryIndex];
        if (artifact == null) return false;

        if (targetUnit.equippedArtifacts == null)
            targetUnit.equippedArtifacts = new List<ArtifactData>();

        if (targetUnit.equippedArtifacts.Count >= MaxArtifactsPerUnit)
            return false;

        ArtifactInventory.RemoveAt(inventoryIndex);
        targetUnit.equippedArtifacts.Add(artifact);

        OnArtifactInventoryChanged?.Invoke();
        if (Instance != null)
        {
            Instance.RefreshSquadUI();
        }
        return true;
    }

    public static void ApplyEquippedArtifactsToStatus(SquadUnit squadUnit, RuntimeUnitStatus status)
    {
        if (squadUnit == null || status == null || squadUnit.equippedArtifacts == null || squadUnit.equippedArtifacts.Count == 0)
            return;

        for (int i = 0; i < squadUnit.equippedArtifacts.Count; i++)
        {
            ArtifactData art = squadUnit.equippedArtifacts[i];
            if (art != null)
            {
                art.ApplyTo(status, art);
            }
        }
        status.RefreshCurrentPoolsFromStats();
    }
}
