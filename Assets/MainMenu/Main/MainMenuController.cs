using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Панели меню")]
    [Tooltip("Всплывающее окно настроек")]
    public GameObject settingsPanel;

    [Header("Настройки перехода")]
    [Tooltip("Имя сцены глобальной карты для кнопки Новая игра")]
    public string globalMapSceneName = "GlobalMapScene";

    [Header("Элементы настроек")]
    public Slider volumeSlider;
    public Toggle fullscreenToggle;

    private void Start()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(GameAudioManager.Instance.MasterVolume);
            volumeSlider.onValueChanged.AddListener((val) => SetVolume(val));
        }
        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }

        // Автоматически добавляем звук клика ко всем кнопкам и переключателям на сцене (включая Canvas и закрытые окна)
        GameAudioManager.Instance.RefreshSceneButtonSounds();
    }

    public void OnNewGameClicked()
    {
        Debug.Log("[MainMenu] Запуск новой игры -> Сброс забега и переход на " + globalMapSceneName);
        RunManager.ResetRun();
        SceneManager.LoadScene(globalMapSceneName);
    }

    public void OnContinueClicked()
    {
        Debug.Log("[MainMenu] Продолжить игру (сохранения пока нет)");
    }

    public void OnSettingsClicked()
    {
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

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
    }
}
