using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Компактная фишка артефакта в сумке отряда на глобальной карте.
/// Поддерживает подсказку при наведении и перетаскивание (Drag & Drop) на карточку миньона.
/// </summary>
public class ArtifactSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
{
    public ArtifactData Artifact { get; private set; }
    public int InventoryIndex { get; private set; } = -1;

    private Image frameImage;
    private Outline frameOutline;
    private Image iconImage;

    private Canvas rootCanvas;
    private GameObject dragGhost;
    private RectTransform dragGhostRect;

    public void Setup(ArtifactData artifact, int index)
    {
        Artifact = artifact;
        InventoryIndex = index;

        EnsureVisuals();

        if (artifact != null)
        {
            iconImage.sprite = artifact.icon;
            iconImage.enabled = artifact.icon != null;
            iconImage.color = Color.white;

            bool isPowerful = artifact.rarity == ArtifactRarity.Powerful;
            frameOutline.effectColor = isPowerful
                ? new Color(1f, 0.82f, 0.25f, 1f)
                : new Color(0.68f, 0.52f, 0.92f, 0.95f);
            frameImage.color = isPowerful
                ? new Color(0.18f, 0.14f, 0.08f, 0.95f)
                : new Color(0.12f, 0.12f, 0.18f, 0.95f);
        }
    }

    private void EnsureVisuals()
    {
        if (frameImage == null) frameImage = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
        frameImage.raycastTarget = true;

        if (frameOutline == null) frameOutline = GetComponent<Outline>() ?? gameObject.AddComponent<Outline>();
        frameOutline.effectDistance = new Vector2(1.5f, -1.5f);

        if (iconImage == null)
        {
            Transform child = transform.Find("Icon");
            if (child == null)
            {
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconGo.transform.SetParent(transform, false);
                RectTransform rt = iconGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(6f, 6f);
                rt.offsetMax = new Vector2(-6f, -6f);
                iconImage = iconGo.GetComponent<Image>();
            }
            else
            {
                iconImage = child.GetComponent<Image>();
            }
        }
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Artifact == null || dragGhost != null) return;
        string body = $"{Artifact.GetFormattedEffectsRichText()}\n<color=#B0BEC5><i>Перетащите на миньона</i></color>";
        GlobalMapTooltip.Instance?.Show(Artifact.artifactName, body, transform.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        GlobalMapTooltip.Instance?.Hide();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Artifact == null) return;
        GlobalMapTooltip.Instance?.Hide();

        rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas == null) return;

        dragGhost = new GameObject("ArtifactDragGhost", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dragGhost.transform.SetParent(rootCanvas.transform, false);
        dragGhost.transform.SetAsLastSibling();

        dragGhostRect = dragGhost.GetComponent<RectTransform>();
        dragGhostRect.sizeDelta = new Vector2(46f, 46f);
        dragGhostRect.position = eventData.position;

        Image ghostImg = dragGhost.GetComponent<Image>();
        ghostImg.sprite = Artifact.icon;
        ghostImg.preserveAspect = true;
        ghostImg.raycastTarget = false;
        ghostImg.color = new Color(1f, 1f, 1f, 0.92f);

        if (iconImage != null)
        {
            iconImage.color = new Color(1f, 1f, 1f, 0.35f);
        }

        if (SquadManager.Instance != null)
        {
            SquadManager.Instance.SetCardsDragHighlight(true);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (dragGhostRect != null)
        {
            dragGhostRect.position = eventData.position;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (dragGhost != null)
        {
            Destroy(dragGhost);
            dragGhost = null;
            dragGhostRect = null;
        }

        if (iconImage != null)
        {
            iconImage.color = Color.white;
        }

        if (SquadManager.Instance != null)
        {
            SquadManager.Instance.SetCardsDragHighlight(false);
        }
    }

    private void OnDisable()
    {
        if (dragGhost != null)
        {
            Destroy(dragGhost);
            dragGhost = null;
        }
    }
}
