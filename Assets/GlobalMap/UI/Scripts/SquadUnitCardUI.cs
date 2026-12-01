using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SquadUnitCardUI : MonoBehaviour
{
    [Header("UI элементы")]
    public Image cardBackground;
    public Outline cardOutline;
    public TextMeshProUGUI unitNameText;
    public TextMeshProUGUI tierText;
    public TextMeshProUGUI statusText;
    public Image statusBadge;
    public Image unitIcon;
    public Button cardButton;

    private void Awake()
    {
        if (cardOutline == null)
        {
            cardOutline = GetComponent<Outline>();
        }
    }

    public void Setup(SquadUnit squadUnit, System.Action onClick)
    {
        if (squadUnit == null || squadUnit.blueprint == null) return;
        UnitBlueprint blueprint = squadUnit.blueprint;
        bool isSelected = squadUnit.isSelectedForBattle;

        if (unitIcon != null && blueprint.icon != null)
        {
            unitIcon.sprite = blueprint.icon;
        }

        if (unitNameText != null)
        {
            unitNameText.text = blueprint.classData != null ? blueprint.classData.className : blueprint.unitName;
        }

        if (tierText != null)
        {
            tierText.text = blueprint.tierData != null ? blueprint.tierData.tierName : "Уровень 1";
            if (blueprint.tierData != null)
            {
                switch (blueprint.tierData.tierType)
                {
                    case UnitTier.Copper:
                        tierText.color = new Color(0.85f, 0.55f, 0.35f); // Медный
                        break;
                    case UnitTier.Iron:
                        tierText.color = new Color(0.75f, 0.85f, 0.95f); // Серебристый
                        break;
                    case UnitTier.Gold:
                        tierText.color = new Color(1f, 0.84f, 0.0f); // Золотой
                        break;
                }
            }
        }
        if (isSelected)
        {
            // Состояние: В БОЮ
            if (cardOutline != null)
            {
                cardOutline.enabled = true;
                cardOutline.effectColor = new Color(0.2f, 0.95f, 0.4f, 1f); // Яркая изумрудная обводка
                cardOutline.effectDistance = new Vector2(2.5f, -2.5f);
            }
            if (cardBackground != null) cardBackground.color = new Color(0.12f, 0.20f, 0.15f, 0.95f);
            if (statusText != null)
            {
                statusText.text = "В БОЮ";
                statusText.color = new Color(0.25f, 0.95f, 0.4f);
            }
            if (statusBadge != null) statusBadge.color = new Color(0.1f, 0.35f, 0.15f, 0.85f);
        }
        else
        {
            // Состояние: В РЕЗЕРВЕ
            if (cardOutline != null)
            {
                cardOutline.enabled = true;
                cardOutline.effectColor = new Color(0.35f, 0.4f, 0.48f, 0.5f); //Серая рамка
                cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
            }
            if (cardBackground != null) cardBackground.color = new Color(0.11f, 0.12f, 0.15f, 0.85f);
            if (statusText != null)
            {
                statusText.text = "В РЕЗЕРВЕ";
                statusText.color = new Color(0.65f, 0.65f, 0.7f);
            }
            if (statusBadge != null) statusBadge.color = new Color(0.18f, 0.2f, 0.24f, 0.7f);
        }

        if (cardButton != null)
        {
            UIButtonSound btnSound = cardButton.GetComponent<UIButtonSound>();
            if (btnSound == null) btnSound = cardButton.gameObject.AddComponent<UIButtonSound>();
            btnSound.soundType = ButtonSoundType.None; // Звук выбора миньона воспроизводится в ToggleUnitSelection

            cardButton.onClick.RemoveAllListeners();
            cardButton.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}
