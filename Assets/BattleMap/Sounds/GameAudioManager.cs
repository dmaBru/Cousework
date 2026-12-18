using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Глобальный менеджер звуковых настроек, звуков интерфейса и фоновой музыки карт.
/// Сохраняет общую громкость (AudioListener.volume) и громкость музыки в PlayerPrefs.
/// </summary>
public class GameAudioManager : MonoBehaviour
{
    public enum MusicMapType
    {
        None,
        GlobalMap,
        BattleMap
    }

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

    public const string VOLUME_PREFS_KEY = "MasterVolume_Pref";
    public const string MUSIC_VOLUME_PREFS_KEY = "MusicVolume_Pref";

    [Header("UI звуки")]
    [SerializeField] private AudioClip buttonClickClip;
    [SerializeField] private AudioClip abilitySelectClip;
    [SerializeField] private AudioClip sliderZipperClip;
    [SerializeField] private AudioClip unitSelectClip;
    [SerializeField] private AudioClip nodeSelectClip;

    [Header("Музыка глобальной карты")]
    [SerializeField] private AudioClip[] globalMapMusicTracks;

    [Header("Музыка карты битвы")]
    [SerializeField] private AudioClip[] battleMapMusicTracks;

    private AudioSource uiAudioSource;
    private AudioSource musicAudioSource;
    private float lastPreviewTime = 0f;
    private float musicVolume = 1f;

    private MusicMapType currentMapType = MusicMapType.None;
    private AudioClip[] activePlaylist;
    private int lastTrackIndex = -1;
    private bool isMusicPlayingRequested = false;
    private bool isAppPaused = false;

    public float MasterVolume
    {
        get => AudioListener.volume;
        set => SetVolume(value, false);
    }

    public float MusicVolume
    {
        get => musicVolume;
        set => SetMusicVolume(value, false);
    }

    public AudioClip CurrentMusicClip => musicAudioSource != null ? musicAudioSource.clip : null;
    public bool IsMusicPlaying => musicAudioSource != null && musicAudioSource.isPlaying;
    public MusicMapType CurrentMapType => currentMapType;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        InitAudioSources();
        LoadClips();
        LoadMusicTracks();
        ApplySavedVolumes();
    }

    private void Start()
    {
        if (!isMusicPlayingRequested && currentMapType == MusicMapType.None)
        {
            UpdateMusicForScene(SceneManager.GetActiveScene().name);
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        isAppPaused = pauseStatus;
    }

    private void Update()
    {
        if (!isMusicPlayingRequested || isAppPaused || musicAudioSource == null) return;
        if (activePlaylist == null || activePlaylist.Length == 0) return;

        if (!musicAudioSource.isPlaying && !AudioListener.pause)
        {
            PlayNextRandomTrack(avoidPrevious: true);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySavedVolumes();
        UpdateMusicForScene(scene.name);

        RefreshSceneButtonSounds();
        StopAllCoroutines();
        StartCoroutine(RefreshButtonSoundsEndOfFrame());
    }

    private System.Collections.IEnumerator RefreshButtonSoundsEndOfFrame()
    {
        yield return null;
        RefreshSceneButtonSounds();
    }

    private void ApplySavedVolumes()
    {
        float savedMaster = PlayerPrefs.GetFloat(VOLUME_PREFS_KEY, 1f);
        AudioListener.volume = Mathf.Clamp01(savedMaster);

        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MUSIC_VOLUME_PREFS_KEY, 1f));
        if (musicAudioSource != null)
        {
            musicAudioSource.volume = musicVolume;
        }
    }

    /// <summary>
    /// Переключает плейлист фоновой музыки в зависимости от загруженной сцены.
    /// </summary>
    public void UpdateMusicForScene(string sceneName)
    {
        if (sceneName == "GlobalMapScene")
        {
            SwitchPlaylist(MusicMapType.GlobalMap, globalMapMusicTracks);
        }
        else if (sceneName == "BattleScene")
        {
            SwitchPlaylist(MusicMapType.BattleMap, battleMapMusicTracks);
        }
        else
        {
            StopMusic();
        }
    }

    private void SwitchPlaylist(MusicMapType mapType, AudioClip[] rawPlaylist)
    {
        if (rawPlaylist == null || rawPlaylist.Length == 0)
        {
            LoadMusicTracks();
            rawPlaylist = mapType == MusicMapType.GlobalMap ? globalMapMusicTracks : battleMapMusicTracks;
        }

        AudioClip[] filtered = FilterValidClips(rawPlaylist);
        if (filtered.Length == 0)
        {
            StopMusic();
            return;
        }

        if (currentMapType == mapType && isMusicPlayingRequested && musicAudioSource != null && musicAudioSource.isPlaying)
        {
            return;
        }

        currentMapType = mapType;
        activePlaylist = filtered;
        lastTrackIndex = -1;
        isMusicPlayingRequested = true;
        PlayNextRandomTrack(avoidPrevious: false);
    }

    public void StopMusic()
    {
        isMusicPlayingRequested = false;
        currentMapType = MusicMapType.None;
        activePlaylist = null;
        lastTrackIndex = -1;
        if (musicAudioSource != null)
        {
            musicAudioSource.Stop();
            musicAudioSource.clip = null;
        }
    }

    public void PlayNextRandomTrack(bool avoidPrevious = true)
    {
        if (activePlaylist == null || activePlaylist.Length == 0) return;
        if (musicAudioSource == null) InitAudioSources();

        int nextIndex = PickNextTrackIndex(activePlaylist.Length, avoidPrevious ? lastTrackIndex : -1);
        if (nextIndex < 0 || nextIndex >= activePlaylist.Length) return;

        lastTrackIndex = nextIndex;
        AudioClip nextClip = activePlaylist[nextIndex];
        musicAudioSource.clip = nextClip;
        musicAudioSource.volume = musicVolume;
        musicAudioSource.Play();
    }

    /// <summary>
    /// Выбирает случайный индекс следующего трека, избегая немедленного повтора предыдущего (если треков >= 2).
    /// </summary>
    public static int PickNextTrackIndex(int trackCount, int previousIndex)
    {
        if (trackCount <= 0) return -1;
        if (trackCount == 1) return 0;
        if (previousIndex < 0 || previousIndex >= trackCount)
        {
            return Random.Range(0, trackCount);
        }

        int offset = Random.Range(0, trackCount - 1);
        return (previousIndex + 1 + offset) % trackCount;
    }

    private static AudioClip[] FilterValidClips(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return new AudioClip[0];
        var valid = new List<AudioClip>(clips.Length);
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null) valid.Add(clips[i]);
        }
        return valid.ToArray();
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

    private void InitAudioSources()
    {
        AudioSource[] existing = GetComponents<AudioSource>();
        if (uiAudioSource == null)
        {
            uiAudioSource = existing.Length > 0 ? existing[0] : gameObject.AddComponent<AudioSource>();
        }
        uiAudioSource.playOnAwake = false;
        uiAudioSource.loop = false;
        uiAudioSource.spatialBlend = 0f; // 2D звук интерфейса
        uiAudioSource.ignoreListenerPause = true; // Звучит даже при паузе

        if (musicAudioSource == null)
        {
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && existing[i] != uiAudioSource)
                {
                    musicAudioSource = existing[i];
                    break;
                }
            }
            if (musicAudioSource == null)
            {
                musicAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        musicAudioSource.playOnAwake = false;
        musicAudioSource.loop = false;
        musicAudioSource.spatialBlend = 0f;
        musicAudioSource.ignoreListenerPause = true;
        musicAudioSource.volume = musicVolume;
    }

    private void LoadClips()
    {
        buttonClickClip = LoadResourceClip(buttonClickClip, "UI_ButtonClick");
        abilitySelectClip = LoadResourceClip(abilitySelectClip, "UI_AbilitySelect");
        sliderZipperClip = LoadResourceClip(sliderZipperClip, "UI_SliderZipper");
        unitSelectClip = LoadResourceClip(unitSelectClip, "UI_UnitSelect");
        nodeSelectClip = LoadResourceClip(nodeSelectClip, "UI_NodeSelect");
    }

    private void LoadMusicTracks()
    {
        globalMapMusicTracks = LoadTrackArray(globalMapMusicTracks, "Music/GlobalMap1", "Music/GlobalMap2");
        battleMapMusicTracks = LoadTrackArray(battleMapMusicTracks, "Music/BattleMap1", "Music/BattleMap2");
    }

    private AudioClip[] LoadTrackArray(AudioClip[] current, params string[] resourcePaths)
    {
        if (FilterValidClips(current).Length > 0) return current;

        var loaded = new List<AudioClip>(resourcePaths.Length);
        for (int i = 0; i < resourcePaths.Length; i++)
        {
            AudioClip clip = Resources.Load<AudioClip>(resourcePaths[i]);
            if (clip != null) loaded.Add(clip);
        }
        return loaded.ToArray();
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
    /// Устанавливает общую громкость всех звуков и музыки (AudioListener.volume) и сохраняет в PlayerPrefs.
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
    /// Устанавливает громкость только фоновой музыки (поверх общей громкости) и сохраняет в PlayerPrefs.
    /// </summary>
    public void SetMusicVolume(float volume, bool playPreview = false)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (musicAudioSource != null)
        {
            musicAudioSource.volume = musicVolume;
        }
        PlayerPrefs.SetFloat(MUSIC_VOLUME_PREFS_KEY, musicVolume);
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
        if (uiAudioSource == null) InitAudioSources();

        uiAudioSource.PlayOneShot(clip, volumeScale);
    }
}
