using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Панели меню")]
    [Tooltip("Всплывающее окно настроек")]
    public GameObject settingsPanel;
    [Tooltip("Магазин мета-прогрессии (Алтарь Душ)")]
    public MainMenuShopUI metaShopUI;

    [Header("Индикатор Душ в главном меню")]
    public TextMeshProUGUI menuSoulsText;
    public Image menuSoulsIcon;

    [Header("Настройки перехода")]
    [Tooltip("Имя сцены глобальной карты для кнопки Новая игра")]
    public string globalMapSceneName = "GlobalMapScene";

    [Header("Элементы настроек")]
    public Slider volumeSlider;
    public Slider musicVolumeSlider;
    public Toggle fullscreenToggle;

    private void Start()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
        if (metaShopUI != null)
        {
            metaShopUI.CloseShop();
        }

        MetaProgressionManager.AddSouls(50);

        MetaProgressionManager.OnSoulsChanged += UpdateMenuSoulsDisplay;
        UpdateMenuSoulsDisplay(MetaProgressionManager.Souls);

        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(GameAudioManager.Instance.MasterVolume);
            volumeSlider.onValueChanged.AddListener((val) => SetVolume(val));
        }
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.SetValueWithoutNotify(GameAudioManager.Instance.MusicVolume);
            musicVolumeSlider.onValueChanged.AddListener((val) => SetMusicVolume(val));
        }
        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }

        // Автоматически добавляем звук клика ко всем кнопкам и переключателям на сцене (включая Canvas и закрытые окна)
        GameAudioManager.Instance.RefreshSceneButtonSounds();
    }

    private void OnDestroy()
    {
        MetaProgressionManager.OnSoulsChanged -= UpdateMenuSoulsDisplay;
    }

    private void UpdateMenuSoulsDisplay(int currentSouls)
    {
        if (menuSoulsIcon != null)
        {
            var cat = MetaProgressionCatalog.Load();
            if (cat != null && cat.soulIcon != null)
            {
                menuSoulsIcon.sprite = cat.soulIcon;
                menuSoulsIcon.preserveAspect = true;
            }
        }
        if (menuSoulsText != null)
        {
            menuSoulsText.text = $"Души: <color=#4DD0E1>{currentSouls}</color>";
        }
    }

    public void OnShopClicked()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (metaShopUI != null) metaShopUI.OpenShop();
    }

    public void OnNewGameClicked()
    {
        Debug.Log("[MainMenu] Запуск новой игры -> Сброс забега и переход на " + globalMapSceneName);
        RunManager.ResetRun();
        SceneManager.LoadScene(globalMapSceneName);
    }

    public void OnSettingsClicked()
    {
        if (metaShopUI != null) metaShopUI.CloseShop();
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
        }
    }

    public void OnCloseSettingsClicked()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
    }

    public void OnQuitClicked()
    {
        Debug.Log("[MainMenu] Выход из игры...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SetVolume(float value)
    {
        GameAudioManager.Instance.SetVolume(value, playPreview: true);
    }

    public void SetMusicVolume(float value)
    {
        GameAudioManager.Instance.SetMusicVolume(value, playPreview: true);
    }

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
    }
}
