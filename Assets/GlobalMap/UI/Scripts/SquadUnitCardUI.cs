using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SquadUnitCardUI : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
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

    [Header("Слоты надетых артефактов (макс 3)")]
    public List<Image> artifactBadges = new List<Image>();

    private SquadUnit boundSquadUnit;
    private bool isDragHighlighted = false;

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
        boundSquadUnit = squadUnit;
        isDragHighlighted = false;
        UnitBlueprint blueprint = squadUnit.blueprint;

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

        ApplyNormalCardAppearance();
        RefreshArtifactBadges();

        if (cardButton != null)
        {
            UIButtonSound btnSound = cardButton.GetComponent<UIButtonSound>();
            if (btnSound == null) btnSound = cardButton.gameObject.AddComponent<UIButtonSound>();
            btnSound.soundType = ButtonSoundType.None; // Звук выбора миньона воспроизводится в ToggleUnitSelection

            cardButton.onClick.RemoveAllListeners();
            cardButton.onClick.AddListener(() => onClick?.Invoke());
        }
    }

    private void ApplyNormalCardAppearance()
    {
        if (boundSquadUnit == null) return;
        bool isSelected = boundSquadUnit.isSelectedForBattle;

        if (isSelected)
        {
            if (cardOutline != null)
            {
                cardOutline.enabled = true;
                cardOutline.effectColor = new Color(0.2f, 0.95f, 0.4f, 1f);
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
            if (cardOutline != null)
            {
                cardOutline.enabled = true;
                cardOutline.effectColor = new Color(0.35f, 0.4f, 0.48f, 0.5f);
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
    }

    public void SetDragHighlight(bool isDragging)
    {
        isDragHighlighted = isDragging;
        if (!isDragging || boundSquadUnit == null)
        {
            ApplyNormalCardAppearance();
            return;
        }

        int equippedCount = boundSquadUnit.equippedArtifacts != null ? boundSquadUnit.equippedArtifacts.Count : 0;
        bool canAccept = equippedCount < SquadManager.MaxArtifactsPerUnit;

        if (cardOutline != null)
        {
            cardOutline.enabled = true;
            cardOutline.effectColor = canAccept
                ? new Color(1f, 0.84f, 0.22f, 1f)
                : new Color(0.85f, 0.28f, 0.28f, 0.85f);
            cardOutline.effectDistance = new Vector2(3.5f, -3.5f);
        }
        if (cardBackground != null)
        {
            cardBackground.color = canAccept
                ? new Color(0.22f, 0.20f, 0.10f, 0.96f)
                : new Color(0.20f, 0.10f, 0.10f, 0.75f);
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (boundSquadUnit == null || eventData == null || eventData.pointerDrag == null) return;

        var draggedSlot = eventData.pointerDrag.GetComponent<ArtifactSlotUI>();
        if (draggedSlot == null || draggedSlot.Artifact == null) return;

        if (SquadManager.TryApplyArtifactToUnit(draggedSlot.InventoryIndex, boundSquadUnit))
        {
            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.PlayAbilitySelect();
            }
        }
        else
        {
            Debug.Log($"[SquadUnitCardUI] На юните уже максимум ({SquadManager.MaxArtifactsPerUnit}) артефактов!");
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (boundSquadUnit == null || boundSquadUnit.blueprint == null || isDragHighlighted) return;

        RuntimeUnitStatus stats = boundSquadUnit.blueprint.CreateRuntimeStatus();
        if (stats == null) return;
        SquadManager.ApplyEquippedArtifactsToStatus(boundSquadUnit, stats);

        int hp = Mathf.RoundToInt(stats.MaxHP.Value);
        int armor = Mathf.RoundToInt(stats.Armor.Value);
        int minD = Mathf.RoundToInt(stats.MinDamage.Value);
        int maxD = Mathf.RoundToInt(stats.MaxDamage.Value);
        int ap = Mathf.RoundToInt(stats.ActionPoints.Value);
        int init = Mathf.RoundToInt(stats.Initiative.Value);
        int acc = Mathf.RoundToInt(stats.Accuracy.Value);
        int eva = Mathf.RoundToInt(stats.Evasion.Value);

        var sb = new StringBuilder();
        sb.Append($"HP: <b>{hp}</b> | Броня: <b>{armor}</b> | Урон: <b>{minD}-{maxD}</b>\n");
        sb.Append($"ОД: <b>{ap}</b> | Иниц: <b>{init}</b> | Точн: <b>{acc}%</b> | Укл: <b>{eva}%</b>");

        int eqCount = boundSquadUnit.equippedArtifacts != null ? boundSquadUnit.equippedArtifacts.Count : 0;
        sb.Append($"\n\nАртефакты ({eqCount}/{SquadManager.MaxArtifactsPerUnit}):");
        if (eqCount == 0)
        {
            sb.Append("\n<color=#90A4AE>Нет наложенных артефактов</color>");
        }
        else
        {
            foreach (var art in boundSquadUnit.equippedArtifacts)
            {
                if (art == null) continue;
                sb.Append($"\n• <b>{art.artifactName}</b>: {art.GetFormattedEffectsRichText(singleLine: true)}");
            }
        }

        GlobalMapTooltip.Instance?.Show(boundSquadUnit.blueprint.unitName, sb.ToString(), transform.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        GlobalMapTooltip.Instance?.Hide();
    }

    private void RefreshArtifactBadges()
    {
        EnsureArtifactBadgeSlots();
        int count = boundSquadUnit != null && boundSquadUnit.equippedArtifacts != null
            ? boundSquadUnit.equippedArtifacts.Count
            : 0;

        for (int i = 0; i < artifactBadges.Count; i++)
        {
            Image badgeImg = artifactBadges[i];
            if (badgeImg == null) continue;

            Transform slotRoot = badgeImg.transform.parent != null && badgeImg.transform.parent.name.StartsWith("ArtBadge_")
                ? badgeImg.transform.parent
                : badgeImg.transform;

            if (i < count && boundSquadUnit.equippedArtifacts[i] != null)
            {
                slotRoot.gameObject.SetActive(true);
                badgeImg.sprite = boundSquadUnit.equippedArtifacts[i].icon;
                badgeImg.enabled = badgeImg.sprite != null;
            }
            else
            {
                slotRoot.gameObject.SetActive(false);
            }
        }
    }

    private void EnsureArtifactBadgeSlots()
    {
        if (artifactBadges.Count >= SquadManager.MaxArtifactsPerUnit) return;

        for (int i = artifactBadges.Count; i < SquadManager.MaxArtifactsPerUnit; i++)
        {
            string holderName = $"ArtBadge_{i}";
            Transform existing = transform.Find(holderName);
            GameObject holder;
            if (existing != null)
            {
                holder = existing.gameObject;
            }
            else
            {
                holder = new GameObject(holderName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
                holder.transform.SetParent(transform, false);

                var hrt = holder.GetComponent<RectTransform>();
                hrt.anchorMin = new Vector2(1f, 1f);
                hrt.anchorMax = new Vector2(1f, 1f);
                hrt.pivot = new Vector2(1f, 1f);
                hrt.sizeDelta = new Vector2(22f, 22f);
                hrt.anchoredPosition = new Vector2(-6f, -8f - i * 26f);

                var bg = holder.GetComponent<Image>();
                bg.color = new Color(0.08f, 0.09f, 0.13f, 0.92f);
                bg.raycastTarget = false;

                var ol = holder.GetComponent<Outline>();
                ol.effectColor = new Color(0.95f, 0.78f, 0.28f, 0.95f);
                ol.effectDistance = new Vector2(1f, -1f);

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconGo.transform.SetParent(holder.transform, false);
                var irt = iconGo.GetComponent<RectTransform>();
                irt.anchorMin = Vector2.zero;
                irt.anchorMax = Vector2.one;
                irt.offsetMin = new Vector2(2f, 2f);
                irt.offsetMax = new Vector2(-2f, -2f);
                var img = iconGo.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            Image badgeIcon = holder.transform.Find("Icon")?.GetComponent<Image>() ?? holder.GetComponent<Image>();
            artifactBadges.Add(badgeIcon);
        }
    }
}
