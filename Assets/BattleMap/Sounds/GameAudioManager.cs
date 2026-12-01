using UnityEngine;

/// <summary>
/// Глобальный менеджер звуковых настроек и системных звуков интерфейса (кнопки, способности).
/// Сохраняет громкость в PlayerPrefs и управляет AudioListener.volume между сценами.
/// </summary>
public class GameAudioManager : MonoBehaviour
{
    private static GameAudioManager _instance;
    public static GameAudioManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<GameAudioManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("GameAudioManager");
                    _instance = go.AddComponent<GameAudioManager>();
                }
            }
            return _instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeAudioSystem()
    {
        var _ = Instance;
    }

    private const string VOLUME_PREFS_KEY = "MasterVolume_Pref";

    [Header("UI звуки")]
    [SerializeField] private AudioClip buttonClickClip;
    [SerializeField] private AudioClip abilitySelectClip;
    [SerializeField] private AudioClip sliderZipperClip;
    [SerializeField] private AudioClip unitSelectClip;
    [SerializeField] private AudioClip nodeSelectClip;

    private AudioSource uiAudioSource;
    private float lastPreviewTime = 0f;

    public float MasterVolume
    {
        get => AudioListener.volume;
        set => SetVolume(value, false);
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        InitAudioSource();
        LoadClips();

        // Загрузка сохраненной громкости
        float savedVolume = PlayerPrefs.GetFloat(VOLUME_PREFS_KEY, 1f);
        AudioListener.volume = Mathf.Clamp01(savedVolume);
    }

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        // Гарантируем правильную громкость при загрузке любой сцены
        float savedVolume = PlayerPrefs.GetFloat(VOLUME_PREFS_KEY, 1f);
        AudioListener.volume = Mathf.Clamp01(savedVolume);

        RefreshSceneButtonSounds();
        StopAllCoroutines();
        StartCoroutine(RefreshButtonSoundsEndOfFrame());
    }

    private System.Collections.IEnumerator RefreshButtonSoundsEndOfFrame()
    {
        yield return null;
        RefreshSceneButtonSounds();
    }

    /// <summary>
    /// Назначает звук клика на все кнопки и переключатели текущей сцены (включая неактивные окна UI).
    /// </summary>
    public void RefreshSceneButtonSounds()
    {
        foreach (var btn in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (btn.GetComponent<UIButtonSound>() == null)
            {
                btn.gameObject.AddComponent<UIButtonSound>();
            }
        }

        foreach (var toggle in FindObjectsByType<UnityEngine.UI.Toggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (toggle.GetComponent<UIButtonSound>() == null)
            {
                toggle.gameObject.AddComponent<UIButtonSound>();
            }
        }
    }

    private void InitAudioSource()
    {
        if (uiAudioSource == null)
        {
            uiAudioSource = GetComponent<AudioSource>();
            if (uiAudioSource == null)
            {
                uiAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        uiAudioSource.playOnAwake = false;
        uiAudioSource.loop = false;
        uiAudioSource.spatialBlend = 0f; // 2D звук интерфейса
        uiAudioSource.ignoreListenerPause = true; // Звучит даже при паузе
    }

    private void LoadClips()
    {
        buttonClickClip = LoadResourceClip(buttonClickClip, "UI_ButtonClick");
        abilitySelectClip = LoadResourceClip(abilitySelectClip, "UI_AbilitySelect");
        sliderZipperClip = LoadResourceClip(sliderZipperClip, "UI_SliderZipper");
        unitSelectClip = LoadResourceClip(unitSelectClip, "UI_UnitSelect");
        nodeSelectClip = LoadResourceClip(nodeSelectClip, "UI_NodeSelect");
    }

    private AudioClip LoadResourceClip(AudioClip current, string resourceName)
    {
        if (current == null)
        {
            current = Resources.Load<AudioClip>(resourceName);
        }
        if (current != null && current.loadState == AudioDataLoadState.Unloaded)
        {
            current.LoadAudioData();
        }
        return current;
    }

    /// <summary>
    /// Устанавливает громкость звука и сохраняет в PlayerPrefs.
    /// При playPreview = true проигрывает звук молнии/замка для ползунка.
    /// </summary>
    public void SetVolume(float volume, bool playPreview = false)
    {
        volume = Mathf.Clamp01(volume);
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat(VOLUME_PREFS_KEY, volume);
        PlayerPrefs.Save();

        if (playPreview && Time.unscaledTime - lastPreviewTime > 0.035f)
        {
            lastPreviewTime = Time.unscaledTime;
            PlayZipperTick();
        }
    }

    /// <summary>
    /// Воспроизводит звук нажатия на кнопку UI (тактильный негромкий щелчок).
    /// </summary>
    public void PlayButtonClick()
    {
        if (buttonClickClip == null) LoadClips();
        PlayClip(buttonClickClip, 1f);
    }

    /// <summary>
    /// Воспроизводит звук зубца молнии/замка при движении ползунка.
    /// </summary>
    public void PlayZipperTick()
    {
        if (sliderZipperClip == null) LoadClips();
        PlayClip(sliderZipperClip, 1f);
    }

    /// <summary>
    /// Воспроизводит звук выбора юнита / миньона.
    /// </summary>
    public void PlayUnitSelect()
    {
        if (unitSelectClip == null) LoadClips();
        PlayClip(unitSelectClip, 1f);
    }

    /// <summary>
    /// Воспроизводит звук выбора узла на глобальной карте.
    /// </summary>
    public void PlayNodeSelect()
    {
        if (nodeSelectClip == null) LoadClips();
        PlayClip(nodeSelectClip, 1f);
    }

    /// <summary>
    /// Воспроизводит звук выбора способности.
    /// </summary>
    public void PlayAbilitySelect()
    {
        if (abilitySelectClip == null) LoadClips();
        PlayClip(abilitySelectClip, 1f);
    }

    private void PlayClip(AudioClip clip, float volumeScale)
    {
        if (clip == null) return;
        if (uiAudioSource == null) InitAudioSource();

        uiAudioSource.PlayOneShot(clip, volumeScale);
    }
}
