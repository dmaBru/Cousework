using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Постоянная мета-прогрессия игрока между забегами: Души, купленные заклинания Некроманта и открытые артефакты.
/// Сохраняется в PlayerPrefs автоматически при каждом изменении.
/// </summary>
public static class MetaProgressionManager
{
    private const string KeySouls = "MetaProg_Souls";
    private const string KeyUnlockedSpells = "MetaProg_UnlockedSpells";
    private const string KeyUnlockedArtifacts = "MetaProg_UnlockedArtifacts";

    private static bool initialized = false;
    private static int souls = 0;
    private static readonly HashSet<string> unlockedSpells = new HashSet<string>();
    private static readonly HashSet<string> unlockedArtifacts = new HashSet<string>();

    public static event Action<int> OnSoulsChanged;
    public static event Action OnUnlocksChanged;

    public static int Souls
    {
        get
        {
            EnsureLoaded();
            return souls;
        }
    }

    public static void EnsureLoaded()
    {
        if (initialized) return;
        initialized = true;

        souls = Mathf.Max(0, PlayerPrefs.GetInt(KeySouls, 0));
        LoadIdSet(PlayerPrefs.GetString(KeyUnlockedSpells, string.Empty), unlockedSpells);
        LoadIdSet(PlayerPrefs.GetString(KeyUnlockedArtifacts, string.Empty), unlockedArtifacts);
    }

    public static void AddSouls(int amount)
    {
        if (amount <= 0) return;
        EnsureLoaded();
        souls += amount;
        PlayerPrefs.SetInt(KeySouls, souls);
        PlayerPrefs.Save();
        OnSoulsChanged?.Invoke(souls);
    }

    public static bool TrySpendSouls(int amount)
    {
        EnsureLoaded();
        if (amount <= 0 || souls < amount) return false;
        souls -= amount;
        PlayerPrefs.SetInt(KeySouls, souls);
        PlayerPrefs.Save();
        OnSoulsChanged?.Invoke(souls);
        return true;
    }

    public static bool IsSpellUnlocked(string spellId)
    {
        if (string.IsNullOrEmpty(spellId)) return false;
        EnsureLoaded();
        return unlockedSpells.Contains(spellId);
    }

    public static bool IsArtifactUnlocked(string artifactId)
    {
        if (string.IsNullOrEmpty(artifactId)) return false;
        EnsureLoaded();
        return unlockedArtifacts.Contains(artifactId);
    }

    public static bool IsArtifactUnlocked(ArtifactData artifact)
    {
        return artifact != null && IsArtifactUnlocked(artifact.GetUniqueId());
    }

    public static bool TryUnlockSpell(SpellShopEntry entry)
    {
        if (entry == null || entry.ability == null) return false;
        string id = entry.GetUniqueId();
        if (string.IsNullOrEmpty(id)) return false;

        EnsureLoaded();
        if (unlockedSpells.Contains(id)) return false;
        if (!TrySpendSouls(entry.soulPrice)) return false;

        unlockedSpells.Add(id);
        SaveIdSet(KeyUnlockedSpells, unlockedSpells);
        OnUnlocksChanged?.Invoke();
        return true;
    }

    public static bool TryUnlockArtifact(ArtifactData artifact)
    {
        if (artifact == null) return false;
        string id = artifact.GetUniqueId();
        if (string.IsNullOrEmpty(id)) return false;

        EnsureLoaded();
        if (unlockedArtifacts.Contains(id)) return false;
        if (!TrySpendSouls(artifact.soulPrice)) return false;

        unlockedArtifacts.Add(id);
        SaveIdSet(KeyUnlockedArtifacts, unlockedArtifacts);
        OnUnlocksChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Возвращает все заклинания, открытые игроком для Некроманта в бою.
    /// </summary>
    public static List<AbilityData> GetUnlockedNecromancerSpells()
    {
        EnsureLoaded();
        var result = new List<AbilityData>();
        var catalog = MetaProgressionCatalog.Load();
        if (catalog == null || catalog.unlockableSpells == null) return result;

        foreach (var entry in catalog.unlockableSpells)
        {
            if (entry != null && entry.ability != null && IsSpellUnlocked(entry.GetUniqueId()))
            {
                if (!result.Contains(entry.ability))
                    result.Add(entry.ability);
            }
        }
        return result;
    }

    /// <summary>
    /// Возвращает все артефакты, разблокированные в главном меню для ассортимента Торговца.
    /// </summary>
    public static List<ArtifactData> GetUnlockedArtifacts()
    {
        EnsureLoaded();
        var result = new List<ArtifactData>();
        var catalog = MetaProgressionCatalog.Load();
        if (catalog == null || catalog.unlockableArtifacts == null) return result;

        foreach (var artifact in catalog.unlockableArtifacts)
        {
            if (artifact != null && IsArtifactUnlocked(artifact.GetUniqueId()))
            {
                result.Add(artifact);
            }
        }
        return result;
    }

    /// <summary>
    /// Полный сброс сохранённой мета-прогрессии (используется в тестах и при отладке).
    /// </summary>
    public static void ResetProgress()
    {
        initialized = true;
        souls = 0;
        unlockedSpells.Clear();
        unlockedArtifacts.Clear();

        PlayerPrefs.DeleteKey(KeySouls);
        PlayerPrefs.DeleteKey(KeyUnlockedSpells);
        PlayerPrefs.DeleteKey(KeyUnlockedArtifacts);
        PlayerPrefs.Save();

        OnSoulsChanged?.Invoke(souls);
        OnUnlocksChanged?.Invoke();
    }

    private static void LoadIdSet(string serialized, HashSet<string> target)
    {
        target.Clear();
        if (string.IsNullOrEmpty(serialized)) return;

        string[] parts = serialized.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string part in parts)
        {
            string trimmed = part.Trim();
            if (!string.IsNullOrEmpty(trimmed))
                target.Add(trimmed);
        }
    }

    private static void SaveIdSet(string key, HashSet<string> set)
    {
        PlayerPrefs.SetString(key, string.Join(";", set));
        PlayerPrefs.Save();
    }
}
