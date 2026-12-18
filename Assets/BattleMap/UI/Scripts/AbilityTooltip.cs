using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Всплывающая подсказка (Tooltip), отображающая название, стоимость в ОД, дальность и описание способности при наведении.
/// </summary>
public class AbilityTooltip : MonoBehaviour
{
    private static AbilityTooltip _instance;
    public static AbilityTooltip Instance => _instance;

    [Header("Элементы UI подсказки")]
    public GameObject tooltipPanel;
    public Image abilityIconImage;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI costRangeText;
    public TextMeshProUGUI descriptionText;

    private RectTransform panelRect;
    private Canvas parentCanvas;

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }

        EnsureUIExists();
    }

    private void Start()
    {
        Hide();
    }

    public void Show(AbilityData ability, Vector3 triggerPosition)
    {
        if (ability == null) return;
        EnsureUIExists();

        if (titleText != null)
        {
            titleText.text = ability.abilityName;
        }

        if (costRangeText != null)
        {
            string rangeStr = ability.range > 0 ? $" | Дальность: {ability.range}" : " | На себя";
            costRangeText.text = $"<color=#FFD54F>{ability.apCost} ОД</color>{rangeStr}";
        }

        if (descriptionText != null)
        {
            descriptionText.text = !string.IsNullOrEmpty(ability.description) 
                ? ability.description 
                : GetDefaultDescription(ability);
        }

        if (abilityIconImage != null)
        {
            if (ability.icon != null)
            {
                abilityIconImage.gameObject.SetActive(true);
                abilityIconImage.sprite = ability.icon;
            }
            else
            {
                abilityIconImage.gameObject.SetActive(false);
            }
        }

        if (tooltipPanel != null)
        {
            tooltipPanel.SetActive(true);
            tooltipPanel.transform.SetAsLastSibling();

            // Позиционируем подсказку над кнопкой с отступом
            if (panelRect != null)
            {
                Vector3 newPos = triggerPosition + new Vector3(0, 100f, 0);
                // Ограничиваем экраном
                float halfWidth = panelRect.rect.width * 0.5f;
                newPos.x = Mathf.Clamp(newPos.x, halfWidth + 10f, Screen.width - halfWidth - 10f);
                newPos.y = Mathf.Clamp(newPos.y, panelRect.rect.height * 0.5f + 10f, Screen.height - 50f);
                panelRect.position = newPos;
            }
        }
    }

    public void Hide()
    {
        if (tooltipPanel != null)
        {
            tooltipPanel.SetActive(false);
        }
    }

    private string GetDefaultDescription(AbilityData ability)
    {
        if (ability is AimedShotAbility) return "Наносит меткий одиночный выстрел по врагу на дальней дистанции.";
        if (ability is AreaShotAbility) return "Залп градом стрел по области из 7 гексов вокруг выбранной цели.";
        if (ability is LungeAbility) return "Стремительный колющий выпад копьем с повышенным уроном.";
        if (ability is ShieldWallAbilitiy) return "Защитная стойка со щитом, блокирующая удары и снижающая урон.";
        if (ability is WideSlashAbility) return "Широкий рубящий круговой взмах мечом с сокрушительным уроном.";
        if (ability is PrayAbility) return "Священная молитва, восстанавливающая здоровье воину.";
        if (ability is LifeDrainAbility) return "Похищает жизненную силу противника, нанося урон и исцеляя некроманта.";
        if (ability is ResurrectAbility) return "Воскрешает павшего врага как союзного бойца на поле боя и в армии.";
        if (ability is BossCommanderHealAbility) return "Командирское благословение, восстанавливающее здоровье союзникам.";
        if (ability is WeaknessCurseAbility) return "Накладывает проклятие на врага, временно снижая его урон и броню.";
        if (ability is DarkWaveAbility) return "Накрывает область из 7 гексов тёмной волной, нанося умеренный урон только врагам.";
        if (ability is DarkMendAbility) return "Восстанавливает здоровье выбранному союзному миньону.";
        return "Боевая способность отряда.";
    }

    private void EnsureUIExists()
    {
        if (tooltipPanel != null)
        {
            if (panelRect == null) panelRect = tooltipPanel.GetComponent<RectTransform>();
            return;
        }

        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null) parentCanvas = FindAnyObjectByType<Canvas>();
        if (parentCanvas == null) return;

        // Панель подсказки
        GameObject panelObj = new GameObject("AbilityTooltipPanel");
        panelObj.transform.SetParent(parentCanvas.transform, false);
        panelRect = panelObj.AddComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(300, 110);
        panelRect.pivot = new Vector2(0.5f, 0f);

        var bg = panelObj.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.09f, 0.13f, 0.95f);

        var outline = panelObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.85f, 0.7f, 0.35f, 0.9f);
        outline.effectDistance = new Vector2(2, -2);

        var vlg = panelObj.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(14, 14, 10, 10);
        vlg.spacing = 4;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;

        // Заголовок (Название способности)
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(panelObj.transform, false);
        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.fontSize = 18;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = new Color(1f, 0.88f, 0.45f);
        titleObj.GetComponent<RectTransform>().sizeDelta = new Vector2(270, 24);

        // Стоимость и дальность
        GameObject costObj = new GameObject("CostRange");
        costObj.transform.SetParent(panelObj.transform, false);
        costRangeText = costObj.AddComponent<TextMeshProUGUI>();
        costRangeText.fontSize = 14;
        costRangeText.color = new Color(0.8f, 0.85f, 0.9f);
        costObj.GetComponent<RectTransform>().sizeDelta = new Vector2(270, 20);

        // Описание
        GameObject descObj = new GameObject("Description");
        descObj.transform.SetParent(panelObj.transform, false);
        descriptionText = descObj.AddComponent<TextMeshProUGUI>();
        descriptionText.fontSize = 13;
        descriptionText.color = new Color(0.92f, 0.92f, 0.92f);
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        descObj.GetComponent<RectTransform>().sizeDelta = new Vector2(270, 42);

        tooltipPanel = panelObj;
        tooltipPanel.SetActive(false);
    }
}
