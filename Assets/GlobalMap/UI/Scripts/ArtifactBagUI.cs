using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Управляет компактной сумкой артефактов в нижней панели глобальной карты.
/// Слоты имеют небольшой размер (50x50 px), чтобы отчётливо уступать по масштабу карточкам миньонов.
/// </summary>
public class ArtifactBagUI : MonoBehaviour
{
    public static ArtifactBagUI Instance { get; private set; }

    [Header("Элементы UI сумки")]
    public TextMeshProUGUI labelText;
    public Transform slotsContainer;

    private readonly List<ArtifactSlotUI> spawnedSlots = new List<ArtifactSlotUI>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(this);

        EnsureLayout();
    }

    private void OnEnable()
    {
        SquadManager.OnArtifactInventoryChanged += RefreshBag;
        RefreshBag();
    }

    private void OnDisable()
    {
        SquadManager.OnArtifactInventoryChanged -= RefreshBag;
    }

    public void RefreshBag()
    {
        EnsureLayout();
        if (slotsContainer == null) return;

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            if (spawnedSlots[i] != null)
                Destroy(spawnedSlots[i].gameObject);
        }
        spawnedSlots.Clear();

        var inv = SquadManager.ArtifactInventory;
        int count = inv != null ? inv.Count : 0;

        if (labelText != null)
        {
            labelText.text = count > 0
                ? $"Артефакты ({count}): <color=#B0BEC5><size=15>перетащите на миньона</size></color>"
                : "<color=#78909C>Сумка артефактов пуста — открывайте их в меню и покупайте у Торговца</color>";
        }

        if (inv == null) return;

        for (int i = 0; i < inv.Count; i++)
        {
            if (inv[i] == null) continue;

            var slotObj = new GameObject($"ArtifactSlot_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(LayoutElement), typeof(ArtifactSlotUI));
            slotObj.transform.SetParent(slotsContainer, false);

            var srt = slotObj.GetComponent<RectTransform>();
            srt.sizeDelta = new Vector2(46f, 46f);

            var le = slotObj.GetComponent<LayoutElement>();
            le.preferredWidth = 46f;
            le.preferredHeight = 46f;
            le.minWidth = 46f;
            le.minHeight = 46f;

            var slotUi = slotObj.GetComponent<ArtifactSlotUI>();
            slotUi.Setup(inv[i], i);
            spawnedSlots.Add(slotUi);
        }
    }

    private void EnsureLayout()
    {
        if (labelText == null)
        {
            labelText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (slotsContainer == null)
        {
            Transform existing = transform.Find("ArtifactSlotsContainer");
            if (existing != null)
            {
                slotsContainer = existing;
            }
            else
            {
                var containerGo = new GameObject("ArtifactSlotsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                containerGo.transform.SetParent(transform, false);
                var rt = containerGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.offsetMin = new Vector2(360f, 4f);
                rt.offsetMax = new Vector2(-12f, -4f);

                var hlg = containerGo.GetComponent<HorizontalLayoutGroup>();
                hlg.spacing = 8f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
                slotsContainer = containerGo.transform;
            }
        }

        if (labelText != null)
        {
            var lrt = labelText.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(0f, 1f);
            lrt.pivot = new Vector2(0f, 0.5f);
            lrt.anchoredPosition = new Vector2(12f, 0f);
            lrt.sizeDelta = new Vector2(340f, 0f);
            labelText.alignment = TextAlignmentOptions.MidlineLeft;
            labelText.fontSize = 16f;
        }
    }
}
