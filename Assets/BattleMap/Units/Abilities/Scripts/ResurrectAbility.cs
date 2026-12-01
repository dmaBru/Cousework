using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Ability_Resurrect", menuName = "Tactical/Abilities/ResurrectAbility")]
public class ResurrectAbility : AbilityData
{
    public override bool targetsCorpse => true;

    private void Reset()
    {
        abilityName = "Воскрешение мертвых";
        apCost = 10;
        range = 2;
        valueMultiplier = 1.0f;
    }

    public override void Execute(Unit user, Unit target)
    {
        if (user == null || target == null) return;

        Vector2Int cellCoords = target.gridPosition;
        Vector3 resurrectVfxPos = target.transform.position;

        // Определяем класс поверженного врага
        UnitClass enemyClass = (target.blueprint != null && target.blueprint.classData != null)
            ? target.blueprint.classData.classType
            : UnitClass.Swordsman;

        // Подбираем чертеж союзного бойца нежити соответствующего класса
        UnitBlueprint undeadBp = GetUndeadBlueprintForClass(enemyClass);
        if (undeadBp == null)
        {
            Debug.LogError($"[ResurrectAbility] Не найден чертеж нежити для класса {enemyClass}!");
            return;
        }

        Debug.Log($"[ResurrectAbility] {user.blueprint.unitName} воскрешает труп {target.blueprint.unitName} ({enemyClass}) как {undeadBp.unitName} на клетке {cellCoords}!");

        BattleAudioManager.Instance?.PlayResurrectionSound();
        SpawnVfx(vfxPrefab, resurrectVfxPos);

        // 1. Удаляем труп врага с арены
        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.deadBodies.Remove(target);
        }
        if (Application.isPlaying) Destroy(target.gameObject);
        else DestroyImmediate(target.gameObject);

        // 2. Добавляем воскрешенного бойца в постоянный ростер армии на глобальной карте
        var squadUnit = new SquadUnit(undeadBp, isSelected: (SquadManager.SelectedCount < SquadManager.MaxBattleMinions));
        SquadManager.ArmyRoster.Add(squadUnit);
        Debug.Log($"[ResurrectAbility] {undeadBp.unitName} (UID: {squadUnit.uid}) добавлен в глобальный ростер армии! (Выбран в бой: {squadUnit.isSelectedForBattle})");

        // 3. Создаем союзного юнита на поле боя
        GameObject basePrefab = Resources.Load<GameObject>("UnitBase");
        MapGenerator mapGen = user.mapGenerator != null ? user.mapGenerator : Object.FindFirstObjectByType<MapGenerator>();
        if (basePrefab != null && mapGen != null)
        {
            MapGenerator.CellData cellData = mapGen.GetCell(cellCoords);
            GameObject unitObj = Instantiate(basePrefab, cellData.worldPosition, Quaternion.identity);
            Unit newUnit = unitObj.GetComponent<Unit>();
            if (newUnit != null)
            {
                newUnit.visualDatabase = user.visualDatabase != null ? user.visualDatabase : Resources.Load<UnitVisualDatabase>("UnitVisualDatabase");
                newUnit.team = UnitTeam.Player;
                newUnit.squadUnitUid = squadUnit.uid;
                newUnit.Initialize(undeadBp, cellCoords, mapGen);
                newUnit.runtimeStats.currentAp = 0; // Воскрешенный боец начнет действовать со следующего хода

                if (TurnManager.Instance != null && !TurnManager.Instance.allUnits.Contains(newUnit))
                {
                    TurnManager.Instance.allUnits.Add(newUnit);
                }

                if (BattleUnitRosterUI.Instance != null)
                {
                    BattleUnitRosterUI.Instance.RefreshRoster();
                }

                DamagePopup.CreateText(newUnit.transform.position, "+ Восстал!", new Color(0.75f, 0.25f, 0.95f), 6.5f);
            }
        }
        else
        {
            Debug.LogError("[ResurrectAbility] Не удалось загрузить префаб UnitBase или MapGenerator!");
        }
    }

    public static UnitBlueprint GetUndeadBlueprintForClass(UnitClass unitClass)
    {
        switch (unitClass)
        {
            case UnitClass.Swordsman:
                return Resources.Load<UnitBlueprint>("Undead_Swordsman");
            case UnitClass.Spearman:
                return Resources.Load<UnitBlueprint>("Undead_Spearman");
            case UnitClass.Archer:
                return Resources.Load<UnitBlueprint>("Undead_Archer");
            case UnitClass.Necromancer:
                return Resources.Load<UnitBlueprint>("Undead_Necromancer");
            default:
                return Resources.Load<UnitBlueprint>("Undead_Swordsman");
        }
    }
}
