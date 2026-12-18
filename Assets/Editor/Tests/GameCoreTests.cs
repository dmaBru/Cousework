using NUnit.Framework;
using UnityEngine;

public class GameCoreTests
{
    // =========================================================
    // ТЕСТ 1: Ролевая система — расчет модификаторов и защита от отрицательных значений
    // =========================================================
    [Test]
    public void StatSystem_CalculateValueWithModifiers_ClampsToZero()
    {
        // 1. Создаем стат брони с базовым значением 10
        var armorStat = new CharacterStat(10f);

        // 2. Накладываем бафф щита +5
        armorStat.AddModifier(new StatModifier(5f, "ShieldWall"));
        Assert.AreEqual(15f, armorStat.Value, "Бафф брони должен суммироваться с базовым значением");

        // 3. Накладываем сильное проклятие/дебафф -25
        armorStat.AddModifier(new StatModifier(-25f, "ArmorCurse"));

        // Значение должно стать 0, а не -10 (Mathf.Max(0, sum))
        Assert.AreEqual(0f, armorStat.Value, "Характеристика не должна опускаться ниже нуля");
    }

    // =========================================================
    // ТЕСТ 2: Ролевая система — корректное снятие временных баффов по источнику
    // =========================================================
    [Test]
    public void StatSystem_RemoveModifierFromSource_RestoresBaseValue()
    {
        // Базовая инициатива 12
        var initiativeStat = new CharacterStat(12f);

        // Добавляем эффект ускорения от заклинания
        initiativeStat.AddModifier(new StatModifier(6f, "HasteSpell"));
        Assert.AreEqual(18f, initiativeStat.Value);

        // Снимаем эффект заклинания по источнику
        initiativeStat.RemoveModifierFromSource("HasteSpell");

        Assert.AreEqual(12f, initiativeStat.Value, "После снятия эффекта стат должен вернуться к базовому значению");
    }

    // =========================================================
    // ТЕСТ 3: Генерация статуса юнита — пересчет множителей тира (Тир 2 / Золото и т.д.)
    // =========================================================
    [Test]
    public void UnitBlueprint_CreateRuntimeStatus_CalculatesStatsWithTierMultiplier()
    {
        // Создаем тестовые данные класса
        var classData = ScriptableObject.CreateInstance<ClassData>();
        classData.baseHp = 50;
        classData.baseArmor = 10;
        classData.baseAP = 10;

        // Создаем данные тира (множитель x1.5, дополнительная броня +5)
        var tierData = ScriptableObject.CreateInstance<TierData>();
        tierData.statMultiplier = 1.5f;
        tierData.armorBonus = 5;

        var blueprint = ScriptableObject.CreateInstance<UnitBlueprint>();
        blueprint.classData = classData;
        blueprint.tierData = tierData;

        // Генерируем рантайм-статус
        RuntimeUnitStatus status = blueprint.CreateRuntimeStatus();

        // Ожидаем: HP = 50 * 1.5 = 75, Armor = 10 * 1.5 + 5 = 20
        Assert.IsNotNull(status, "Статус юнита должен успешно создаваться");
        Assert.AreEqual(75f, status.MaxHP.Value, "Максимальное здоровье должно учитывать множитель тира");
        Assert.AreEqual(75, status.currentHp, "Текущее здоровье должно быть равно максимуму");
        Assert.AreEqual(20f, status.Armor.Value, "Броня должна учитывать множитель и бонус тира");
        Assert.AreEqual(10, status.currentAp, "Базовые очки действия (AP) должны соответствовать классу");
    }

    // =========================================================
    // ТЕСТ 4: Отряд игрока — ограничение лимита в 5 боевых миньонов
    // =========================================================
    [Test]
    public void SquadSelection_MaxMinionsLimit_PreventsExceedingCapacity()
    {
        SquadManager.ArmyRoster.Clear();

        var bp = ScriptableObject.CreateInstance<UnitBlueprint>();

        // Добавляем 6 миньонов в общий ростер армии
        for (int i = 0; i < 6; i++)
        {
            SquadManager.ArmyRoster.Add(new SquadUnit(bp, false));
        }

        var squadManagerObj = new GameObject("TestSquadManager");
        var squadManager = squadManagerObj.AddComponent<SquadManager>();

        // Выбираем первых 5 миньонов
        for (int i = 0; i < 5; i++)
        {
            squadManager.ToggleUnitSelection(SquadManager.ArmyRoster[i]);
        }
        Assert.AreEqual(5, SquadManager.SelectedCount, "В отряде должно быть ровно 5 миньонов");

        // Пытаемся выбрать 6-го (должен быть заблокирован лимитом MaxBattleMinions)
        squadManager.ToggleUnitSelection(SquadManager.ArmyRoster[5]);

        Assert.AreEqual(5, SquadManager.SelectedCount, "Количество не должно превысить лимит 5");
        Assert.IsFalse(SquadManager.ArmyRoster[5].isSelectedForBattle, "Шестой миньон не должен быть выбран");

        // Очистка за собой
        UnityEngine.Object.DestroyImmediate(squadManagerObj);
        SquadManager.ArmyRoster.Clear();
    }

    // =========================================================
    // ТЕСТ 5: Отряд игрока — независимость выбора одинаковых миньонов (регрессионный тест)
    // =========================================================
    [Test]
    public void SquadSelection_MultipleUnitsOfSameBlueprint_ToggledIndependently()
    {
        SquadManager.ArmyRoster.Clear();

        // Один общий шаблон (например, Копейщик первого тира)
        var sharedBlueprint = ScriptableObject.CreateInstance<UnitBlueprint>();

        // Два разных экземпляра этого копейщика в армии
        var spearmanA = new SquadUnit(sharedBlueprint, false);
        var spearmanB = new SquadUnit(sharedBlueprint, false);

        SquadManager.ArmyRoster.Add(spearmanA);
        SquadManager.ArmyRoster.Add(spearmanB);

        var squadManagerObj = new GameObject("TestSquadManager");
        var squadManager = squadManagerObj.AddComponent<SquadManager>();

        // Выбираем только первого копейщика
        squadManager.ToggleUnitSelection(spearmanA);

        Assert.IsTrue(spearmanA.isSelectedForBattle, "Первый копейщик должен быть выбран");
        Assert.IsFalse(spearmanB.isSelectedForBattle, "Второй копейщик обязан остаться в резерве");
        Assert.AreEqual(1, SquadManager.SelectedCount);

        // Снимаем выбор с первого копейщика
        squadManager.ToggleUnitSelection(spearmanA);

        Assert.IsFalse(spearmanA.isSelectedForBattle);
        Assert.IsFalse(spearmanB.isSelectedForBattle);
        Assert.AreEqual(0, SquadManager.SelectedCount);

        // Очистка за собой
        UnityEngine.Object.DestroyImmediate(squadManagerObj);
        SquadManager.ArmyRoster.Clear();
    }

    // =========================================================
    // ТЕСТ 6: Плейлист карт — случайный выбор следующего трека без повтора подряд
    // =========================================================
    [Test]
    public void GameAudioManager_PickNextTrackIndex_AlternatesAndNeverRepeatsBackToBack()
    {
        Assert.AreEqual(-1, GameAudioManager.PickNextTrackIndex(0, -1));
        Assert.AreEqual(0, GameAudioManager.PickNextTrackIndex(1, 0));

        // При 2 треках каждый следующий обязан чередоваться без повтора
        int prev = GameAudioManager.PickNextTrackIndex(2, -1);
        Assert.IsTrue(prev == 0 || prev == 1);
        for (int i = 0; i < 20; i++)
        {
            int next = GameAudioManager.PickNextTrackIndex(2, prev);
            Assert.AreNotEqual(prev, next, "Следующий трек не должен повторять только что завершившийся");
            prev = next;
        }

        // При 4 треках индекс всегда валиден и не равен предыдущему
        prev = 2;
        for (int i = 0; i < 40; i++)
        {
            int next = GameAudioManager.PickNextTrackIndex(4, prev);
            Assert.GreaterOrEqual(next, 0);
            Assert.Less(next, 4);
            Assert.AreNotEqual(prev, next);
            prev = next;
        }
    }

    // =========================================================
    // ТЕСТ 7: Громкость — общая громкость и громкость музыки независимы
    // =========================================================
    [Test]
    public void GameAudioManager_MasterAndMusicVolume_AreIndependentAndClamped()
    {
        bool hadMaster = PlayerPrefs.HasKey(GameAudioManager.VOLUME_PREFS_KEY);
        float origMaster = PlayerPrefs.GetFloat(GameAudioManager.VOLUME_PREFS_KEY, 1f);
        bool hadMusic = PlayerPrefs.HasKey(GameAudioManager.MUSIC_VOLUME_PREFS_KEY);
        float origMusic = PlayerPrefs.GetFloat(GameAudioManager.MUSIC_VOLUME_PREFS_KEY, 1f);
        float origListenerVol = AudioListener.volume;

        var go = new GameObject("TestAudioManager");
        var mgr = go.AddComponent<GameAudioManager>();

        try
        {
            mgr.SetVolume(0.4f, playPreview: false);
            mgr.SetMusicVolume(0.75f, playPreview: false);

            Assert.AreEqual(0.4f, AudioListener.volume, 0.001f);
            Assert.AreEqual(0.4f, mgr.MasterVolume, 0.001f);
            Assert.AreEqual(0.75f, mgr.MusicVolume, 0.001f);

            // Изменение громкости музыки не должно менять общую громкость AudioListener
            mgr.SetMusicVolume(0.25f, playPreview: false);
            Assert.AreEqual(0.4f, AudioListener.volume, 0.001f);
            Assert.AreEqual(0.25f, mgr.MusicVolume, 0.001f);

            // Ограничение диапазона [0..1]
            mgr.SetVolume(1.8f, playPreview: false);
            mgr.SetMusicVolume(-0.3f, playPreview: false);
            Assert.AreEqual(1f, AudioListener.volume, 0.001f);
            Assert.AreEqual(0f, mgr.MusicVolume, 0.001f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
            AudioListener.volume = origListenerVol;
            if (hadMaster) PlayerPrefs.SetFloat(GameAudioManager.VOLUME_PREFS_KEY, origMaster);
            else PlayerPrefs.DeleteKey(GameAudioManager.VOLUME_PREFS_KEY);
            if (hadMusic) PlayerPrefs.SetFloat(GameAudioManager.MUSIC_VOLUME_PREFS_KEY, origMusic);
            else PlayerPrefs.DeleteKey(GameAudioManager.MUSIC_VOLUME_PREFS_KEY);
            PlayerPrefs.Save();
        }
    }
}