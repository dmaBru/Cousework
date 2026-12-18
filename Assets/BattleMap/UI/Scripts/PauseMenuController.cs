using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Универсальное меню паузы / настроек по нажатию Esc.
/// Позволяет изменить громкость звука в реальном времени и выйти в главное меню.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    private static PauseMenuController _instance;
    public static PauseMenuController Instance => _instance;

    [Header("Панель меню паузы")]
    public GameObject pausePanel;
    public Slider volumeSlider;
    public TextMeshProUGUI volumePercentText;
    public Slider musicVolumeSlider;
    public TextMeshProUGUI musicVolumePercentText;
    public Button resumeButton;
    public Button mainMenuButton;
    public Button quitButton;

    public bool IsPaused { get; private set; } = false;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }

        EnsureUIExists();
    }

    private void Start()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(GameAudioManager.Instance.MasterVolume);
            UpdateVolumeLabel(volumeSlider.value);
            volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.SetValueWithoutNotify(GameAudioManager.Instance.MusicVolume);
            UpdateMusicVolumeLabel(musicVolumeSlider.value);
            musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        }

        if (resumeButton != null)
        {
            resumeButton.onClick.AddListener(ResumeGame);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(OnQuitClicked);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        if (IsPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        IsPaused = true;
        Time.timeScale = 0f;

        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(GameAudioManager.Instance.MasterVolume);
            UpdateVolumeLabel(volumeSlider.value);
        }

        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.SetValueWithoutNotify(GameAudioManager.Instance.MusicVolume);
            UpdateMusicVolumeLabel(musicVolumeSlider.value);
        }

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
            pausePanel.transform.SetAsLastSibling(); // Поверх всего UI
        }
    }

    public void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    private void OnVolumeChanged(float val)
    {
        GameAudioManager.Instance.SetVolume(val, playPreview: true);
        UpdateVolumeLabel(val);
    }

    private void OnMusicVolumeChanged(float val)
    {
        GameAudioManager.Instance.SetMusicVolume(val, playPreview: true);
        UpdateMusicVolumeLabel(val);
    }

    private void UpdateVolumeLabel(float val)
    {
        if (volumePercentText != null)
        {
            volumePercentText.text = $"Звук: {Mathf.RoundToInt(val * 100f)}%";
        }
    }

    private void UpdateMusicVolumeLabel(float val)
    {
        if (musicVolumePercentText != null)
        {
            musicVolumePercentText.text = $"Музыка: {Mathf.RoundToInt(val * 100f)}%";
        }
    }

    public void OnMainMenuClicked()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        SceneManager.LoadScene("MainMenu");
    }

    public void OnQuitClicked()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// Создает стильный UI меню паузы программно, если он еще не назначен на сцене.
    /// </summary>
    private void EnsureUIExists()
    {
        if (pausePanel != null) return;

        Canvas targetCanvas = GetComponentInParent<Canvas>();
        if (targetCanvas == null)
        {
            targetCanvas = FindAnyObjectByType<Canvas>();
        }

        if (targetCanvas == null)
        {
            GameObject canvasGo = new GameObject("PauseMenuCanvas");
            targetCanvas = canvasGo.AddComponent<Canvas>();
            targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            targetCanvas.sortingOrder = 999;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();
        }

        // 1. Корневая панель затемнения
        GameObject panelObj = new GameObject("PausePanel");
        panelObj.transform.SetParent(targetCanvas.transform, false);
        var panelRt = panelObj.AddComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;
        var panelImg = panelObj.AddComponent<Image>();
        panelImg.color = new Color(0.04f, 0.05f, 0.08f, 0.88f); // темное полупрозрачное стекло

        pausePanel = panelObj;

        // 2. Окно меню
        GameObject windowObj = new GameObject("MenuWindow");
        windowObj.transform.SetParent(panelObj.transform, false);
        var winRt = windowObj.AddComponent<RectTransform>();
        winRt.sizeDelta = new Vector2(460, 500);
        winRt.anchoredPosition = Vector2.zero;
        var winImg = windowObj.AddComponent<Image>();
        winImg.color = new Color(0.12f, 0.14f, 0.18f, 0.98f);

        // Рамка окна
        var outline = windowObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.75f, 0.62f, 0.35f, 0.85f); // золотистая рамка
        outline.effectDistance = new Vector2(2, -2);

        // Вертикальный layout для элементов
        var vlg = windowObj.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(35, 35, 30, 30);
        vlg.spacing = 16;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;

        // Заголовок "ПАУЗА"
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(windowObj.transform, false);
        var titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        titleTmp.text = "ПАУЗА";
        titleTmp.fontSize = 32;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(0.95f, 0.85f, 0.55f);
        titleObj.GetComponent<RectTransform>().sizeDelta = new Vector2(380, 45);

        // Кнопка "Продолжить"
        resumeButton = CreateStyledButton(windowObj.transform, "Продолжить", new Color(0.2f, 0.55f, 0.3f));

        // Ползунки громкости (общая и музыка)
        volumeSlider = CreateSliderBlock(windowObj.transform, "VolumeContainer", "VolumeLabel", out volumePercentText);
        musicVolumeSlider = CreateSliderBlock(windowObj.transform, "MusicVolumeContainer", "MusicVolumeLabel", out musicVolumePercentText);

        // Кнопка "В главное меню"
        mainMenuButton = CreateStyledButton(windowObj.transform, "В главное меню", new Color(0.35f, 0.35f, 0.45f));

        // Кнопка "Выход из игры"
        quitButton = CreateStyledButton(windowObj.transform, "Выход из игры", new Color(0.55f, 0.2f, 0.2f));

        pausePanel.SetActive(false);
    }

    private Slider CreateSliderBlock(Transform parent, string containerName, string labelName, out TextMeshProUGUI labelText)
    {
        GameObject containerObj = new GameObject(containerName);
        containerObj.transform.SetParent(parent, false);
        var containerRt = containerObj.AddComponent<RectTransform>();
        containerRt.sizeDelta = new Vector2(380, 60);
        var containerVlg = containerObj.AddComponent<VerticalLayoutGroup>();
        containerVlg.spacing = 6;
        containerVlg.childAlignment = TextAnchor.MiddleCenter;
        containerVlg.childControlWidth = true;
        containerVlg.childControlHeight = false;

        GameObject labelObj = new GameObject(labelName);
        labelObj.transform.SetParent(containerObj.transform, false);
        labelText = labelObj.AddComponent<TextMeshProUGUI>();
        labelText.fontSize = 20;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = new Color(0.9f, 0.9f, 0.95f);
        labelObj.GetComponent<RectTransform>().sizeDelta = new Vector2(380, 24);

        return CreateStyledSlider(containerObj.transform);
    }

    private Button CreateStyledButton(Transform parent, string label, Color bgColor)
    {
        GameObject btnObj = new GameObject("Button_" + label);
        btnObj.transform.SetParent(parent, false);
        var rt = btnObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(380, 48);

        var img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        var btn = btnObj.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = bgColor;
        colors.highlightedColor = bgColor * 1.25f;
        colors.pressedColor = bgColor * 0.8f;
        btn.colors = colors;

        // Звук клика
        btnObj.AddComponent<UIButtonSound>();

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(btnObj.transform, false);
        var textRt = textObj.AddComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        var tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 20;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        return btn;
    }

    private Slider CreateStyledSlider(Transform parent)
    {
        GameObject sliderObj = new GameObject("Slider");
        sliderObj.transform.SetParent(parent, false);
        var sliderRt = sliderObj.AddComponent<RectTransform>();
        sliderRt.sizeDelta = new Vector2(360, 24);

        var slider = sliderObj.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;

        // Background
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        var bgRt = bgObj.AddComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0, 0.25f);
        bgRt.anchorMax = new Vector2(1, 0.75f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        var bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.2f, 0.22f, 0.28f);

        // Fill Area
        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        var fillAreaRt = fillArea.AddComponent<RectTransform>();
        fillAreaRt.anchorMin = new Vector2(0, 0.25f);
        fillAreaRt.anchorMax = new Vector2(1, 0.75f);
        fillAreaRt.offsetMin = new Vector2(5, 0);
        fillAreaRt.offsetMax = new Vector2(-5, 0);

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        var fillRt = fill.AddComponent<RectTransform>();
        fillRt.sizeDelta = Vector2.zero;
        var fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.85f, 0.7f, 0.35f); // золотой цвет заполнения

        slider.fillRect = fillRt;

        // Handle Slide Area
        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderObj.transform, false);
        var handleAreaRt = handleArea.AddComponent<RectTransform>();
        handleAreaRt.anchorMin = Vector2.zero;
        handleAreaRt.anchorMax = Vector2.one;
        handleAreaRt.offsetMin = new Vector2(10, 0);
        handleAreaRt.offsetMax = new Vector2(-10, 0);

        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        var handleRt = handle.AddComponent<RectTransform>();
        handleRt.sizeDelta = new Vector2(20, 24);
        var handleImg = handle.AddComponent<Image>();
        handleImg.color = Color.white;

        slider.handleRect = handleRt;
        slider.targetGraphic = handleImg;

        return slider;
    }
}
