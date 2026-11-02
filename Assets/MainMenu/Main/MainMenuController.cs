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
            volumeSlider.value = AudioListener.volume;
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }
        if (fullscreenToggle != null)
        {
            fullscreenToggle.isOn = Screen.fullScreen;
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }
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
        AudioListener.volume = value;
    }

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
    }
}
