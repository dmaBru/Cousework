using UnityEngine;

/// <summary>
/// Менеджер звуковых эффектов для тактического боя (BattleMap).
/// Воспроизводит звуки стрельбы, тетивы, ударов, промахов, магии и способностей.
/// Вариации звуков (1, 2) выбираются случайно и взаимоисключающе.
/// </summary>
public class BattleAudioManager : MonoBehaviour
{
    private static BattleAudioManager _instance;
    public static BattleAudioManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<BattleAudioManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("BattleAudioManager");
                    _instance = go.AddComponent<BattleAudioManager>();
                }
            }
            return _instance;
        }
    }

    [Header("Компоненты")]
    [SerializeField] private AudioSource sfxSource;

    [Header("Стрельба лучника")]
    [Tooltip("Звук натягивания тетивы (pulledTitiva)")]
    [SerializeField] private AudioClip pulledTitivaClip;
    [Tooltip("Вариации звука спуска/выстрела стрелы (ArrowShot1, ArrowShot2)")]
    [SerializeField] private AudioClip[] arrowShotClips;

    [Header("Попадания и промахи")]
    [Tooltip("Вариации звука попадания (HitSound1, HitSound2)")]
    [SerializeField] private AudioClip[] hitClips;
    [Tooltip("Вариации звука промаха (MissSound1, MissSound2)")]
    [SerializeField] private AudioClip[] missClips;

    [Header("Способности и магия")]
    [Tooltip("Звук высасывания жизненной силы некроманта (ExhaustionMahicSound)")]
    [SerializeField] private AudioClip exhaustionMagicClip;
    [Tooltip("Звук ритуала воскрешения мертвых (RessurectionMagicSound)")]
    [SerializeField] private AudioClip resurrectionMagicClip;
    [Tooltip("Звук исцеления мечника (HealSound)")]
    [SerializeField] private AudioClip healClip;
    [Tooltip("Вариации звука стены щитов копейщика (ShieldWallSound1, ShieldWallSound2)")]
    [SerializeField] private AudioClip[] shieldWallClips;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        InitAudioSource();
        EnsureClipsLoaded();
    }

    private void InitAudioSource()
    {
        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        }
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f; // 2D звук на все поле боя
    }

    private void EnsureClipsLoaded()
    {
#if UNITY_EDITOR
        if (pulledTitivaClip == null || arrowShotClips == null || arrowShotClips.Length == 0 ||
            hitClips == null || hitClips.Length == 0 || missClips == null || missClips.Length == 0 ||
            exhaustionMagicClip == null || resurrectionMagicClip == null || healClip == null ||
            shieldWallClips == null || shieldWallClips.Length == 0)
        {
            AutoAssignClips();
        }
#endif
    }

#if UNITY_EDITOR
    [ContextMenu("Назначить все звуки из папки Sounds")]
    public void AutoAssignClips()
    {
        pulledTitivaClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/pulledTitiva.mp3");

        arrowShotClips = new AudioClip[]
        {
            UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/ArrowShot1.mp3"),
            UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/ArrowShot2.mp3")
        };

        hitClips = new AudioClip[]
        {
            UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/HitSound1.mp3"),
            UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/HitSound2.mp3")
        };

        missClips = new AudioClip[]
        {
            UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/MissSound1.mp3"),
            UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/MissSound2.mp3")
        };

        shieldWallClips = new AudioClip[]
        {
            UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/ShieldWallSound1.mp3"),
            UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/ShieldWallSound2.mp3")
        };

        exhaustionMagicClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/ExhaustionMahicSound.mp3");
        resurrectionMagicClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/RessurectionMagicSound.mp3");
        healClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BattleMap/Sounds/HealSound.mp3");
    }
#endif

    #region Публичные методы воспроизведения

    /// <summary>
    /// Звук натягивания тетивы лука перед выстрелом (pulledTitiva).
    /// </summary>
    public void PlayPulledTitiva(float volume = 1f)
    {
        PlayClip(pulledTitivaClip, volume);
    }

    /// <summary>
    /// Звук спуска стрелы в сторону цели (случайная вариация ArrowShot 1 или 2).
    /// </summary>
    public void PlayArrowShot(float volume = 1f)
    {
        PlayRandomClip(arrowShotClips, volume);
    }

    /// <summary>
    /// Звук попадания по врагу (случайная вариация HitSound 1 или 2).
    /// </summary>
    public void PlayHitSound(float volume = 1f)
    {
        PlayRandomClip(hitClips, volume);
    }

    /// <summary>
    /// Звук промаха при атаке (случайная вариация MissSound 1 или 2).
    /// </summary>
    public void PlayMissSound(float volume = 1f)
    {
        PlayRandomClip(missClips, volume);
    }

    /// <summary>
    /// Звук высасывания жизненной силы некроманта (ExhaustionMahicSound).
    /// При этом звук удара не воспроизводится.
    /// </summary>
    public void PlayExhaustionMagicSound(float volume = 1f)
    {
        PlayClip(exhaustionMagicClip, volume);
    }

    /// <summary>
    /// Звук ритуала воскрешения вражеского трупа (RessurectionMagicSound).
    /// </summary>
    public void PlayResurrectionSound(float volume = 1f)
    {
        PlayClip(resurrectionMagicClip, volume);
    }

    /// <summary>
    /// Звук способности исцеления мечника (HealSound).
    /// </summary>
    public void PlayHealSound(float volume = 1f)
    {
        PlayClip(healClip, volume);
    }

    /// <summary>
    /// Звук применения способности стены щитов копейщика (случайная вариация ShieldWall 1 или 2).
    /// </summary>
    public void PlayShieldWallSound(float volume = 1f)
    {
        PlayRandomClip(shieldWallClips, volume);
    }

    #endregion

    #region Вспомогательные методы

    private void PlayRandomClip(AudioClip[] clips, float volume)
    {
        if (clips == null || clips.Length == 0) return;
        int index = Random.Range(0, clips.Length);
        AudioClip clip = clips[index];
        if (clip != null)
        {
            PlayClip(clip, volume);
        }
    }

    private void PlayClip(AudioClip clip, float volume)
    {
        if (clip == null) return;
        if (sfxSource == null) InitAudioSource();
        sfxSource.PlayOneShot(clip, volume);
    }

    #endregion
}
