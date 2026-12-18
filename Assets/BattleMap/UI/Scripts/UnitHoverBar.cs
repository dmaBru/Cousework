using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UnitHoverBar : MonoBehaviour
{
    private static UnitHoverBar instance;
    public static UnitHoverBar Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<UnitHoverBar>();
                if (instance == null)
                {
                    GameObject go = new GameObject("UnitHoverBar");
                    instance = go.AddComponent<UnitHoverBar>();
                }
            }
            return instance;
        }
    }

    private Canvas canvas;
    private GameObject panelRoot;
    private TextMeshProUGUI nameText;
    private TextMeshProUGUI forecastText;

    private Image armorFill;
    private Image armorGhost;
    private TextMeshProUGUI armorText;

    private Image hpFill;
    private Image hpGhost;
    private TextMeshProUGUI hpText;

    private Unit currentTarget;
    private float currentHoverHeightOffset = 2.4f;
    private float ghostBlinkTimer = 0f;
    private Sprite whiteSprite;

    private void Awake()
    {
        if (instance == null) instance = this;
        CreateWhiteSprite();
        BuildUIHierarchy();
        Hide();
    }

    private void CreateWhiteSprite()
    {
        if (whiteSprite == null)
        {
            whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
        }
    }

    private void LateUpdate()
    {
        if (currentTarget == null || !panelRoot.activeSelf) return;

        transform.position = currentTarget.transform.position + Vector3.up * currentHoverHeightOffset;

        if (Camera.main != null)
        {
            transform.forward = Camera.main.transform.forward;
        }

        // Мигание фантомных полосок
        ghostBlinkTimer += Time.deltaTime * 6f;
        float blinkAlpha = Mathf.PingPong(ghostBlinkTimer, 0.4f) + 0.6f;
        if (armorGhost != null && armorGhost.gameObject.activeSelf)
        {
            Color c = armorGhost.color;
            c.a = blinkAlpha;
            armorGhost.color = c;
        }
        if (hpGhost != null && hpGhost.gameObject.activeSelf)
        {
            Color c = hpGhost.color;
            c.a = blinkAlpha;
            hpGhost.color = c;
        }
    }

    public void Show(Unit target, Unit attacker, AbilityData ability, MapGenerator map)
    {
        if (target == null || target.isDead)
        {
            Hide();
            return;
        }

        currentTarget = target;
        currentHoverHeightOffset = CalculateHoverHeightOffset(target);
        panelRoot.SetActive(true);
        transform.position = currentTarget.transform.position + Vector3.up * currentHoverHeightOffset;

        nameText.text = target.blueprint != null ? target.blueprint.unitName : "Враг";

        int maxHp = Mathf.Max(1, Mathf.RoundToInt(target.runtimeStats.MaxHP.Value));
        int curHp = target.runtimeStats.currentHp;

        int maxArmor = Mathf.Max(1, Mathf.RoundToInt(target.runtimeStats.Armor.Value));
        int curArmor = target.runtimeStats.currentArmor;

        float hpPercent = Mathf.Clamp01((float)curHp / maxHp);
        float armorPercent = Mathf.Clamp01((float)curArmor / maxArmor);

        hpFill.fillAmount = hpPercent;
        armorFill.fillAmount = armorPercent;

        bool isForecasting = false;

        if (attacker != null && ability != null && !attacker.isDead)
        {
            int dist = GetHexDistance(attacker.gridPosition, target.gridPosition);
            int heightDiff = 0;
            if (map != null)
            {
                heightDiff = Mathf.Abs(map.GetCell(attacker.gridPosition).heightLevel - map.GetCell(target.gridPosition).heightLevel);
            }

            bool inRange = dist <= ability.range;
            bool heightValid = (ability.range > 1) || (heightDiff <= 1);

            if (inRange && heightValid)
            {
                if (!ability.isDamageAbility)
                {
                    if (ability.targetsEnemyOnly && forecastText != null)
                    {
                        forecastText.text = "<color=#CE93D8>Наложение проклятия</color>";
                        forecastText.gameObject.SetActive(true);
                    }
                    else if (forecastText != null)
                    {
                        forecastText.gameObject.SetActive(false);
                    }
                }
                else
                {
                    isForecasting = true;

                    // Расчет ожидаемого урона
                    float minD = attacker.runtimeStats.MinDamage.Value * ability.valueMultiplier;
                    float maxD = attacker.runtimeStats.MaxDamage.Value * ability.valueMultiplier;
                    float avgD = (minD + maxD) * 0.5f;

                    int predictedArmorLoss = 0;
                    int predictedHpLoss = 0;

                    if (curArmor > 0)
                    {
                        predictedArmorLoss = Mathf.Min(curArmor, Mathf.RoundToInt(avgD));
                        predictedHpLoss = Mathf.Min(curHp, Mathf.RoundToInt(avgD * 0.2f));
                    }
                    else
                    {
                        predictedArmorLoss = 0;
                        predictedHpLoss = Mathf.Min(curHp, Mathf.RoundToInt(avgD));
                    }

                    int remArmor = Mathf.Max(0, curArmor - predictedArmorLoss);
                    int remHp = Mathf.Max(0, curHp - predictedHpLoss);

                    // Настройка фантомных полосок
                    armorGhost.gameObject.SetActive(predictedArmorLoss > 0);
                    armorGhost.fillAmount = armorPercent;
                    armorFill.fillAmount = Mathf.Clamp01((float)remArmor / maxArmor);

                    hpGhost.gameObject.SetActive(predictedHpLoss > 0);
                    hpGhost.fillAmount = hpPercent;
                    hpFill.fillAmount = Mathf.Clamp01((float)remHp / maxHp);

                    // Наглядный показ изменения статов: 10 -> 4 (-6)
                    if (predictedArmorLoss > 0)
                    {
                        armorText.text = $"Броня: {curArmor} <color=#FFA726>-> {remArmor} (-{predictedArmorLoss})</color>";
                    }
                    else
                    {
                        armorText.text = $"Броня: {curArmor} / {maxArmor}";
                    }

                    hpText.text = $"HP: {curHp} <color=#FF5252>-> {remHp} (-{predictedHpLoss})</color>";

                    // Расчет шанса попадания
                    int hitChance = Mathf.Clamp((int)(attacker.runtimeStats.Accuracy.Value - target.runtimeStats.Evasion.Value), 10, 95);
                    forecastText.text = $"<color=#FFD54F>Урон: ~{Mathf.RoundToInt(avgD)}</color> <color=#B0BEC5>| Шанс: {hitChance}%</color>";
                    forecastText.gameObject.SetActive(true);
                }
            }
            else if (!heightValid)
            {
                forecastText.text = "<color=#FF5252>Разница высот > 1 (слишком высоко)</color>";
                forecastText.gameObject.SetActive(true);
            }
            else
            {
                forecastText.text = $"<color=#9E9E9E>Слишком далеко (дист: {dist}, радиус: {ability.range})</color>";
                forecastText.gameObject.SetActive(true);
            }
        }

        if (!isForecasting)
        {
            armorGhost.gameObject.SetActive(false);
            hpGhost.gameObject.SetActive(false);
            armorText.text = $"Броня: {curArmor} / {maxArmor}";
            hpText.text = $"HP: {curHp} / {maxHp}";
            if (attacker == null || ability == null)
            {
                forecastText.gameObject.SetActive(false);
            }
        }
    }

    public void Hide()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
        currentTarget = null;
    }

    private float CalculateHoverHeightOffset(Unit target)
    {
        if (target == null) return 2.4f;

        float minOffset = target.IsBoss() ? 3.85f : 2.35f;
        float topY = target.transform.position.y;
        bool foundBounds = false;

        Renderer[] rends = target.GetComponentsInChildren<Renderer>();
        foreach (var r in rends)
        {
            if (r == null || r is LineRenderer) continue;
            if (!foundBounds || r.bounds.max.y > topY)
            {
                topY = r.bounds.max.y;
                foundBounds = true;
            }
        }

        if (foundBounds)
        {
            float visualOffset = (topY - target.transform.position.y) + 0.65f;
            return Mathf.Max(minOffset, visualOffset);
        }

        return minOffset;
    }

    private int GetHexDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Max(
            Mathf.Abs(a.x - b.x),
            Mathf.Abs(a.y - b.y),
            Mathf.Abs((a.x + a.y) - (b.x + b.y))
        );
    }

    private void BuildUIHierarchy()
    {
        CreateWhiteSprite();

        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        transform.localScale = Vector3.one * 0.009f;

        panelRoot = new GameObject("PanelRoot");
        panelRoot.transform.SetParent(transform, false);

        var bgImg = panelRoot.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.1f, 0.14f, 0.92f);
        bgImg.rectTransform.sizeDelta = new Vector2(180f, 66f);

        var nameGo = new GameObject("NameText");
        nameGo.transform.SetParent(panelRoot.transform, false);
        nameText = nameGo.AddComponent<TextMeshProUGUI>();
        nameText.fontSize = 11.5f;
        nameText.fontStyle = FontStyles.Bold;
        nameText.alignment = TextAlignmentOptions.Center;
        nameText.color = Color.white;
        nameText.rectTransform.anchoredPosition = new Vector2(0f, 21f);
        nameText.rectTransform.sizeDelta = new Vector2(170f, 18f);

        // Полоса брони
        var armorBg = new GameObject("ArmorBG").AddComponent<Image>();
        armorBg.transform.SetParent(panelRoot.transform, false);
        armorBg.color = new Color(0.16f, 0.2f, 0.26f, 0.95f);
        armorBg.rectTransform.anchoredPosition = new Vector2(0f, 8f);
        armorBg.rectTransform.sizeDelta = new Vector2(160f, 9.5f);

        armorGhost = new GameObject("ArmorGhost").AddComponent<Image>();
        armorGhost.transform.SetParent(armorBg.transform, false);
        armorGhost.sprite = whiteSprite; // Назначаем белый спрайт!
        armorGhost.color = new Color(1f, 0.65f, 0.2f, 1f);
        armorGhost.type = Image.Type.Filled;
        armorGhost.fillMethod = Image.FillMethod.Horizontal;
        armorGhost.rectTransform.sizeDelta = new Vector2(160f, 9.5f);

        armorFill = new GameObject("ArmorFill").AddComponent<Image>();
        armorFill.transform.SetParent(armorBg.transform, false);
        armorFill.sprite = whiteSprite; // Назначаем белый спрайт!
        armorFill.color = new Color(0.68f, 0.78f, 0.92f, 1f);
        armorFill.type = Image.Type.Filled;
        armorFill.fillMethod = Image.FillMethod.Horizontal;
        armorFill.rectTransform.sizeDelta = new Vector2(160f, 9.5f);

        var armorTextGo = new GameObject("ArmorText").AddComponent<TextMeshProUGUI>();
        armorTextGo.transform.SetParent(armorBg.transform, false);
        armorText = armorTextGo;
        armorText.fontSize = 8f;
        armorText.alignment = TextAlignmentOptions.Center;
        armorText.color = Color.white;
        armorText.rectTransform.sizeDelta = new Vector2(160f, 12f);

        // Полоса здоровья
        var hpBg = new GameObject("HpBG").AddComponent<Image>();
        hpBg.transform.SetParent(panelRoot.transform, false);
        hpBg.color = new Color(0.24f, 0.08f, 0.08f, 0.95f);
        hpBg.rectTransform.anchoredPosition = new Vector2(0f, -4f);
        hpBg.rectTransform.sizeDelta = new Vector2(160f, 9.5f);

        hpGhost = new GameObject("HpGhost").AddComponent<Image>();
        hpGhost.transform.SetParent(hpBg.transform, false);
        hpGhost.sprite = whiteSprite; // Назначаем белый спрайт!
        hpGhost.color = new Color(1f, 0.85f, 0.25f, 1f);
        hpGhost.type = Image.Type.Filled;
        hpGhost.fillMethod = Image.FillMethod.Horizontal;
        hpGhost.rectTransform.sizeDelta = new Vector2(160f, 9.5f);

        hpFill = new GameObject("HpFill").AddComponent<Image>();
        hpFill.transform.SetParent(hpBg.transform, false);
        hpFill.sprite = whiteSprite; // Назначаем белый спрайт!
        hpFill.color = new Color(0.92f, 0.22f, 0.22f, 1f);
        hpFill.type = Image.Type.Filled;
        hpFill.fillMethod = Image.FillMethod.Horizontal;
        hpFill.rectTransform.sizeDelta = new Vector2(160f, 9.5f);

        var hpTextGo = new GameObject("HpText").AddComponent<TextMeshProUGUI>();
        hpTextGo.transform.SetParent(hpBg.transform, false);
        hpText = hpTextGo;
        hpText.fontSize = 8f;
        hpText.alignment = TextAlignmentOptions.Center;
        hpText.color = Color.white;
        hpText.rectTransform.sizeDelta = new Vector2(160f, 12f);

        // Строка прогноза
        var fGo = new GameObject("ForecastText").AddComponent<TextMeshProUGUI>();
        fGo.transform.SetParent(panelRoot.transform, false);
        forecastText = fGo;
        forecastText.fontSize = 9.5f;
        forecastText.fontStyle = FontStyles.Bold;
        forecastText.alignment = TextAlignmentOptions.Center;
        forecastText.rectTransform.anchoredPosition = new Vector2(0f, -19f);
        forecastText.rectTransform.sizeDelta = new Vector2(170f, 14f);
    }
}