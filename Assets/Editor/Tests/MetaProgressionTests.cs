using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class MetaProgressionTests
{
    [SetUp]
    public void SetUp()
    {
        MetaProgressionManager.ResetProgress();
        RunManager.ResetRun();
    }

    [TearDown]
    public void TearDown()
    {
        TurnManager.SetInstanceForTests(null);
        MetaProgressionManager.ResetProgress();
        RunManager.ResetRun();
        foreach (var dp in Object.FindObjectsByType<DamagePopup>(FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(dp.gameObject);
        }
        foreach (var bam in Object.FindObjectsByType<BattleAudioManager>(FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(bam.gameObject);
        }
    }

    [Test]
    public void StatSystem_PercentMultiplier_CombinesWithFlatModifiers()
    {
        var damage = new CharacterStat(6f);
        damage.AddModifier(new StatModifier(4f, "BerserkerRing", StatModifierType.Flat));
        damage.AddModifier(new StatModifier(1.5f, "GodsPower", StatModifierType.PercentMult));

        Assert.AreEqual(15f, damage.Value, 0.001f);

        damage.RemoveModifierFromSource("GodsPower");
        Assert.AreEqual(10f, damage.Value, 0.001f);
    }

    [Test]
    public void MetaProgression_SoulsAndUnlocks_PersistCorrectly()
    {
        MetaProgressionCatalog catalog = MetaProgressionCatalog.Load(forceReload: true);
        Assert.IsNotNull(catalog, "MetaProgressionCatalog должен загружаться из Resources");
        Assert.IsNotEmpty(catalog.unlockableArtifacts, "В каталоге должны быть артефакты");
        Assert.IsNotEmpty(catalog.unlockableSpells, "В каталоге должны быть заклинания");

        ArtifactData cheapArt = catalog.unlockableArtifacts[0];
        SpellShopEntry firstSpell = catalog.unlockableSpells[0];

        Assert.IsFalse(MetaProgressionManager.TryUnlockArtifact(cheapArt));

        MetaProgressionManager.AddSouls(cheapArt.soulPrice + firstSpell.soulPrice);
        Assert.IsTrue(MetaProgressionManager.TryUnlockArtifact(cheapArt));
        Assert.IsTrue(MetaProgressionManager.TryUnlockSpell(firstSpell));
        Assert.IsFalse(MetaProgressionManager.TryUnlockArtifact(cheapArt), "Повторная покупка того же артефакта должна быть запрещена");
        Assert.AreEqual(0, MetaProgressionManager.Souls);

        var unlockedArtifacts = MetaProgressionManager.GetUnlockedArtifacts();
        Assert.AreEqual(1, unlockedArtifacts.Count);
        Assert.AreEqual(cheapArt, unlockedArtifacts[0]);

        var unlockedSpells = MetaProgressionManager.GetUnlockedNecromancerSpells();
        Assert.AreEqual(1, unlockedSpells.Count);
        Assert.AreEqual(firstSpell.ability, unlockedSpells[0]);
    }

    [Test]
    public void SquadArtifacts_EnforceMax3PerUnit_AndApplyToRuntimeStats()
    {
        ArtifactData godsPower = ScriptableObject.CreateInstance<ArtifactData>();
        godsPower.artifactId = "test_gods";
        godsPower.modifiers = new List<ArtifactStatModifierEntry>
        {
            new ArtifactStatModifierEntry { stat = StatSystem.MinDamage, modifierType = StatModifierType.PercentMult, value = 1.5f },
            new ArtifactStatModifierEntry { stat = StatSystem.MaxDamage, modifierType = StatModifierType.PercentMult, value = 1.5f },
            new ArtifactStatModifierEntry { stat = StatSystem.Evasion, modifierType = StatModifierType.Flat, value = -10f }
        };

        ArtifactData heart = ScriptableObject.CreateInstance<ArtifactData>();
        heart.artifactId = "test_heart";
        heart.modifiers = new List<ArtifactStatModifierEntry>
        {
            new ArtifactStatModifierEntry { stat = StatSystem.MaxHP, modifierType = StatModifierType.Flat, value = 10f }
        };

        var classData = ScriptableObject.CreateInstance<ClassData>();
        classData.classType = UnitClass.Swordsman;
        classData.baseHp = 18;
        classData.baseArmor = 7;
        classData.baseAP = 12;
        classData.baseMinDamage = 4;
        classData.baseMaxDamage = 8;
        classData.baseAccuracy = 80;
        classData.baseEvasion = 15;

        var tierData = ScriptableObject.CreateInstance<TierData>();
        tierData.statMultiplier = 1f;

        var bp = ScriptableObject.CreateInstance<UnitBlueprint>();
        bp.unitName = "Тест-Мечник";
        bp.classData = classData;
        bp.tierData = tierData;

        var su = new SquadUnit(bp, true);
        SquadManager.ArmyRoster.Add(su);

        SquadManager.AddArtifactToInventory(godsPower);
        SquadManager.AddArtifactToInventory(heart);
        SquadManager.AddArtifactToInventory(heart);
        SquadManager.AddArtifactToInventory(heart);

        Assert.AreEqual(4, SquadManager.ArtifactInventory.Count);
        Assert.IsTrue(SquadManager.TryApplyArtifactToUnit(0, su));
        Assert.IsTrue(SquadManager.TryApplyArtifactToUnit(0, su));
        Assert.IsTrue(SquadManager.TryApplyArtifactToUnit(0, su));
        Assert.IsFalse(SquadManager.TryApplyArtifactToUnit(0, su), "На юнита нельзя надеть больше 3 артефактов");
        Assert.AreEqual(3, su.equippedArtifacts.Count);
        Assert.AreEqual(1, SquadManager.ArtifactInventory.Count);

        RuntimeUnitStatus stats = bp.CreateRuntimeStatus();
        SquadManager.ApplyEquippedArtifactsToStatus(su, stats);

        Assert.AreEqual(6f, stats.MinDamage.Value, 0.001f);
        Assert.AreEqual(12f, stats.MaxDamage.Value, 0.001f);
        Assert.AreEqual(5f, stats.Evasion.Value, 0.001f);
        Assert.AreEqual(38f, stats.MaxHP.Value, 0.001f);
        Assert.AreEqual(38, stats.currentHp);

        RunManager.ResetRun();
        Assert.AreEqual(0, SquadManager.ArtifactInventory.Count);
    }

    [Test]
    public void NecromancerSpells_AndEnemySoulRewards_WorkAsDesigned()
    {
        var catalog = MetaProgressionCatalog.Load(forceReload: true);
        Assert.IsNotNull(catalog);

        var necroClass = ScriptableObject.CreateInstance<ClassData>();
        necroClass.classType = UnitClass.Necromancer;
        necroClass.baseHp = 16;
        necroClass.baseAP = 10;
        necroClass.baseMinDamage = 6;
        necroClass.baseMaxDamage = 6;

        var tier = ScriptableObject.CreateInstance<TierData>();
        tier.statMultiplier = 1f;

        var necroBp = ScriptableObject.CreateInstance<UnitBlueprint>();
        necroBp.unitName = "Некромант";
        necroBp.classData = necroClass;
        necroBp.tierData = tier;

        var enemyBp = ScriptableObject.CreateInstance<UnitBlueprint>();
        enemyBp.unitName = "Враг";
        enemyBp.classData = necroClass;
        enemyBp.tierData = tier;

        var bossBp = ScriptableObject.CreateInstance<UnitBlueprint>();
        bossBp.unitName = "Командир";
        bossBp.isBoss = true;
        bossBp.classData = necroClass;
        bossBp.tierData = tier;

        var tmGo = new GameObject("TestTurnManager");
        var tm = tmGo.AddComponent<TurnManager>();
        tm.isBattleOver = true;
        TurnManager.SetInstanceForTests(tm);

        var necroGo = new GameObject("TestNecro");
        var necro = necroGo.AddComponent<Unit>();
        necro.team = UnitTeam.Player;
        necro.blueprint = necroBp;
        necro.runtimeStats = necroBp.CreateRuntimeStatus();
        necro.gridPosition = new Vector2Int(0, 0);

        var allyGo = new GameObject("TestAlly");
        var ally = allyGo.AddComponent<Unit>();
        ally.team = UnitTeam.Player;
        ally.blueprint = enemyBp;
        ally.runtimeStats = enemyBp.CreateRuntimeStatus();
        ally.runtimeStats.currentHp = 6;
        ally.gridPosition = new Vector2Int(1, 0);

        var enemyGo = new GameObject("TestEnemy");
        var enemy = enemyGo.AddComponent<Unit>();
        enemy.team = UnitTeam.Enemy;
        enemy.blueprint = enemyBp;
        enemy.runtimeStats = enemyBp.CreateRuntimeStatus();
        enemy.gridPosition = new Vector2Int(1, 0);

        var bossGo = new GameObject("TestBoss");
        var boss = bossGo.AddComponent<Unit>();
        boss.team = UnitTeam.Enemy;
        boss.blueprint = bossBp;
        boss.runtimeStats = bossBp.CreateRuntimeStatus();
        boss.gridPosition = new Vector2Int(2, 0);

        tm.allUnits.Add(necro);
        tm.allUnits.Add(ally);
        tm.allUnits.Add(enemy);
        tm.allUnits.Add(boss);

        // Проверяем разблокировку заклинания для Некроманта
        Assert.AreEqual(0, necro.GetAvailableAbilities().Count);
        MetaProgressionManager.AddSouls(100);
        Assert.IsTrue(MetaProgressionManager.TryUnlockSpell(catalog.unlockableSpells[0]));
        Assert.AreEqual(1, necro.GetAvailableAbilities().Count);

        // Тёмное восстановление лечит союзника без жертвы HP некроманта
        var mend = ScriptableObject.CreateInstance<DarkMendAbility>();
        mend.minHeal = 5;
        mend.maxHeal = 5;
        mend.Execute(necro, ally);
        Assert.AreEqual(11, ally.runtimeStats.currentHp);
        Assert.AreEqual(16, necro.runtimeStats.currentHp);

        // Проклятие слабости снижает урон и броню врага на заданное число ходов
        var curse = ScriptableObject.CreateInstance<WeaknessCurseAbility>();
        curse.damageReduction = 2;
        curse.armorReduction = 1;
        curse.durationTurns = 2;
        curse.Execute(necro, enemy);
        Assert.AreEqual(4f, enemy.runtimeStats.MinDamage.Value, 0.001f);
        enemy.StartTurn();
        Assert.AreEqual(4f, enemy.runtimeStats.MinDamage.Value, 0.001f);
        enemy.StartTurn();
        Assert.AreEqual(6f, enemy.runtimeStats.MinDamage.Value, 0.001f);

        // Волна тьмы задевает только врага на (1,0), но не трогает союзника на той же клетке/рядом
        ally.gridPosition = new Vector2Int(0, 1);
        enemy.gridPosition = new Vector2Int(1, 0);
        int allyHpBefore = ally.runtimeStats.currentHp;
        int enemyHpBefore = enemy.runtimeStats.currentHp + enemy.runtimeStats.currentArmor;
        var wave = ScriptableObject.CreateInstance<DarkWaveAbility>();
        wave.valueMultiplier = 0.5f;
        wave.ExecuteOnCell(necro, new Vector2Int(1, 0), null);
        Assert.AreEqual(allyHpBefore, ally.runtimeStats.currentHp, "Волна тьмы не должна ранить союзников");
        Assert.Less(enemy.runtimeStats.currentHp + enemy.runtimeStats.currentArmor, enemyHpBefore, "Волна тьмы должна нанести урон врагу");

        // Души за смерть врага (+1) и Босса (+5)
        int soulsBefore = MetaProgressionManager.Souls;
        enemy.Die();
        Assert.AreEqual(soulsBefore + 1, MetaProgressionManager.Souls);
        boss.Die();
        Assert.AreEqual(soulsBefore + 6, MetaProgressionManager.Souls);

        Object.DestroyImmediate(tmGo);
        Object.DestroyImmediate(necroGo);
        Object.DestroyImmediate(allyGo);
        Object.DestroyImmediate(enemyGo);
        Object.DestroyImmediate(bossGo);
    }
}
