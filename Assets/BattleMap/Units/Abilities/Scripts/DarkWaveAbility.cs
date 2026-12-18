using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Ability_DarkWave", menuName = "Tactical/Abilities/DarkWaveAbility")]
public class DarkWaveAbility : AbilityData
{
    [Header("Эффект на задетых врагах")]
    public GameObject hitVfxPrefab;

    public override bool targetsGround => true;
    public override bool targetsEnemyOnly => true;

    private void Reset()
    {
        abilityName = "Волна тьмы";
        description = "Тёмный импульс по области из 7 гексов, наносящий умеренный урон только врагам.";
        apCost = 5;
        range = 3;
        valueMultiplier = 0.55f;
    }

    public override void Execute(Unit user, Unit target)
    {
        if (user == null || target == null) return;
        ExecuteOnCell(user, target.gridPosition, user.mapGenerator);
    }

    public override void ExecuteOnCell(Unit user, Vector2Int targetCell, MapGenerator mapGenerator)
    {
        if (user == null || user.isDead) return;

        MapGenerator map = mapGenerator != null ? mapGenerator : user.mapGenerator;
        Vector3 centerWorldPos = (map != null && map.AllGridCells != null && map.AllGridCells.ContainsKey(targetCell))
            ? map.GetCell(targetCell).worldPosition
            : user.transform.position + user.transform.forward * 2f;

        BattleAudioManager.Instance?.PlayExhaustionMagicSound();
        SpawnVfx(vfxPrefab, centerWorldPos + Vector3.up * 0.7f);

        Vector2Int[] areaOffsets = new Vector2Int[]
        {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0),
            new Vector2Int(1, -1),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, 1)
        };

        var hitUnits = new HashSet<Unit>();
        foreach (var offset in areaOffsets)
        {
            Vector2Int hexCoord = targetCell + offset;
            if (TurnManager.Instance == null) continue;

            Unit unit = TurnManager.Instance.GetUnitAtCell(hexCoord);
            // Волна тьмы задевает исключительно врагов
            if (unit != null && !unit.isDead && unit.team != user.team && !hitUnits.Contains(unit))
            {
                hitUnits.Add(unit);
                float rawDamage = Random.Range(user.runtimeStats.MinDamage.Value, user.runtimeStats.MaxDamage.Value + 1) * valueMultiplier;
                rawDamage = Mathf.Max(1f, rawDamage);

                if (hitVfxPrefab != null)
                {
                    SpawnVfx(hitVfxPrefab, unit.transform.position + Vector3.up * 0.85f);
                }

                Debug.Log($"[DarkWave] Волна тьмы задела врага {unit.blueprint.unitName} на клетке {hexCoord}! Урон: {rawDamage:F1}");
                unit.TakeDamage(rawDamage, pierceArmor: false, playHitSound: true);
            }
        }
    }
}
