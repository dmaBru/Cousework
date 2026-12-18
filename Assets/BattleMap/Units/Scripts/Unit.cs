using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum UnitTeam
{
    Player,
    Enemy
}

public class Unit : MonoBehaviour
{
    [Header("Данные юнита")]
    public UnitBlueprint blueprint;
    public UnitVisualDatabase visualDatabase;
    public UnitTeam team = UnitTeam.Player;
    [Tooltip("UID юнита из SquadManager.ArmyRoster (для удаления при гибели)")]
    public string squadUnitUid;

    [Header("Текущее состояние юнита")]
    public Vector2Int gridPosition;
    public RuntimeUnitStatus runtimeStats;

    [Header("Настройки перемещения")]
    public float moveSpeed = 4f;
    public float jumpHeight = 0.6f;
    public float verticalOffset = 0f;

    [Header("Зона покрытия (перехват при отступлении)")]
    [Range(0f, 1f)]
    [Tooltip("Шанс перехвата при попытке противника отступить из ближнего контакта")]
    public float zoneOfControlInterceptChance = 0.80f;
    [HideInInspector]
    public bool isPinnedThisTurn = false;

    [Header("Состояние смерти")]
    public bool isDead = false;

    [Header("Стрельба лучника")]
    [SerializeField] private GameObject arrowProjectilePrefab;

    public MapGenerator mapGenerator { get; private set; }
    private GameObject currentVisualInstance;
    private Animator unitAnimator;
    public bool isMoving { get; private set; } = false;
    public bool isAttacking { get; private set; } = false;

    public void Initialize(UnitBlueprint data, Vector2Int startCoords, MapGenerator map)
    {
        blueprint = data;
        gridPosition = startCoords;
        mapGenerator = map;

        runtimeStats = blueprint.CreateRuntimeStatus();

        if (team == UnitTeam.Player && !string.IsNullOrEmpty(squadUnitUid))
        {
            SquadUnit su = SquadManager.FindSquadUnitByUid(squadUnitUid);
            if (su != null)
            {
                SquadManager.ApplyEquippedArtifactsToStatus(su, runtimeStats);
            }
        }

        MapGenerator.CellData cell = mapGenerator.GetCell(gridPosition);
        transform.position = GetExactSurfacePosition(cell.worldPosition);

        SpawnVisualModel();
        CreateTeamRing();
    }

    private GameObject teamRingObj;

    private void Start()
    {
        if (teamRingObj == null && !isDead)
        {
            CreateTeamRing();
        }
    }

    public bool IsBoss()
    {
        if (blueprint == null) return false;
        if (blueprint.isBoss) return true;
        if (blueprint.name.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (!string.IsNullOrEmpty(blueprint.unitName) &&
            (blueprint.unitName.IndexOf("Командир", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
             blueprint.unitName.IndexOf("Командор", System.StringComparison.OrdinalIgnoreCase) >= 0))
            return true;
        if (blueprint.classData != null && blueprint.classData.name.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    public void CreateTeamRing()
    {
        if (teamRingObj != null) Destroy(teamRingObj);

        bool isBossEnemy = team == UnitTeam.Enemy && IsBoss();

        teamRingObj = new GameObject("TeamRing");
        teamRingObj.transform.SetParent(transform, false);
        teamRingObj.transform.localPosition = new Vector3(0f, 0.05f, 0f);

        LineRenderer lr = teamRingObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        int segments = isBossEnemy ? 40 : 32;
        lr.positionCount = segments;
        float width = isBossEnemy ? 0.12f : 0.07f;
        lr.startWidth = width;
        lr.endWidth = width;

        float radius = isBossEnemy ? 0.92f : 0.6f;
        Vector3[] points = new Vector3[segments];
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            points[i] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }
        lr.SetPositions(points);

        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("Sprites/Default");
        Material mat = new Material(s);

        Color ringColor;
        if (team == UnitTeam.Player)
        {
            ringColor = new Color(0.15f, 0.95f, 0.45f, 0.85f);   // Изумрудно-зеленый (Союзник)
        }
        else if (isBossEnemy)
        {
            ringColor = new Color(0.72f, 0.2f, 1f, 0.95f);       // Насыщенный фиолетовый (Босс)
        }
        else
        {
            ringColor = new Color(1f, 0.22f, 0.22f, 0.85f);      // Алый (Обычный враг)
        }

        mat.color = ringColor;
        lr.material = mat;
        lr.startColor = ringColor;
        lr.endColor = ringColor;
    }

    private void SpawnVisualModel()
    {
        if (visualDatabase == null || blueprint == null) return;
        if(currentVisualInstance != null)
        {
            Destroy(currentVisualInstance);
        }

        GameObject prefab = visualDatabase.GetVisualPrefab(blueprint.raceData.raceType, blueprint.tierData.tierType, blueprint.classData.classType);

        if(prefab != null)
        {
            currentVisualInstance = Instantiate(prefab, transform);
            currentVisualInstance.transform.localPosition = Vector3.zero;
            currentVisualInstance.transform.localRotation = Quaternion.identity;
            unitAnimator = currentVisualInstance.GetComponentInChildren<Animator>();
        }
    }

    public void StartTurn()
    {
        if (isDead) return;
        runtimeStats.currentAp = (int)runtimeStats.ActionPoints.Value;
        runtimeStats.Evasion.RemoveModifierFromSource("ShieldWall");
        TickTimedStatDebuffs();
        isPinnedThisTurn = false;
    }

    private sealed class TimedDebuffEntry
    {
        public object source;
        public int remainingTurns;
        public List<CharacterStat> affectedStats = new List<CharacterStat>();
    }

    private readonly List<TimedDebuffEntry> activeTimedDebuffs = new List<TimedDebuffEntry>();

    public void ApplyTimedWeaknessCurse(int damageReduction, int armorReduction, int durationTurns)
    {
        if (isDead || runtimeStats == null) return;

        const string sourceTag = "WeaknessCurse";
        RemoveTimedDebuffBySource(sourceTag);

        var entry = new TimedDebuffEntry
        {
            source = sourceTag,
            remainingTurns = Mathf.Max(1, durationTurns)
        };

        if (damageReduction > 0)
        {
            runtimeStats.MinDamage.AddModifier(new StatModifier(-damageReduction, sourceTag));
            runtimeStats.MaxDamage.AddModifier(new StatModifier(-damageReduction, sourceTag));
            entry.affectedStats.Add(runtimeStats.MinDamage);
            entry.affectedStats.Add(runtimeStats.MaxDamage);
        }

        if (armorReduction > 0)
        {
            runtimeStats.Armor.AddModifier(new StatModifier(-armorReduction, sourceTag));
            entry.affectedStats.Add(runtimeStats.Armor);
            runtimeStats.currentArmor = Mathf.Max(0, runtimeStats.currentArmor - armorReduction);
        }

        activeTimedDebuffs.Add(entry);
        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.UpdateStatsDisplay();
        }
    }

    private void TickTimedStatDebuffs()
    {
        for (int i = activeTimedDebuffs.Count - 1; i >= 0; i--)
        {
            var debuff = activeTimedDebuffs[i];
            debuff.remainingTurns--;
            if (debuff.remainingTurns <= 0)
            {
                for (int s = 0; s < debuff.affectedStats.Count; s++)
                {
                    debuff.affectedStats[s]?.RemoveModifierFromSource(debuff.source);
                }
                activeTimedDebuffs.RemoveAt(i);
            }
        }
    }

    private void RemoveTimedDebuffBySource(object source)
    {
        for (int i = activeTimedDebuffs.Count - 1; i >= 0; i--)
        {
            if (Equals(activeTimedDebuffs[i].source, source))
            {
                foreach (var st in activeTimedDebuffs[i].affectedStats)
                {
                    st?.RemoveModifierFromSource(source);
                }
                activeTimedDebuffs.RemoveAt(i);
            }
        }
    }

    #region Получение урона, обработка промаха, исцеление и здоровье

    public void Heal(int amount)
    {
        if (isDead) return;
        int maxHp = Mathf.RoundToInt(runtimeStats.MaxHP.Value);
        runtimeStats.currentHp = Mathf.Min(maxHp, runtimeStats.currentHp + amount);
        DamagePopup.CreateText(transform.position, $"+{amount} HP", new Color(0.25f, 0.95f, 0.35f, 1f));
        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.UpdateStatsDisplay();
        }
    }

    public void ShowMiss(Unit attacker = null)
    {
        DamagePopup.CreateText(transform.position, "ПРОМАХ!", new Color(0.85f, 0.9f, 1f, 1f));

        bool isNecromancer = attacker != null && (
            (attacker.blueprint != null && attacker.blueprint.classData != null && attacker.blueprint.classData.classType == UnitClass.Necromancer) ||
            (attacker.blueprint != null && attacker.blueprint.unitName.IndexOf("некромант", System.StringComparison.OrdinalIgnoreCase) >= 0)
        );

        if (isNecromancer)
        {
            BattleAudioManager.Instance?.PlayExhaustionMagicSound();
        }
        else
        {
            BattleAudioManager.Instance?.PlayMissSound();
        }
    }

    public void TakeDamage(float rawDamage, bool pierceArmor = true, bool playHitSound = true)
    {
        if (isDead) return;

        if (playHitSound)
        {
            BattleAudioManager.Instance?.PlayHitSound();
        }

        int prevHp = runtimeStats.currentHp;
        int prevArmor = runtimeStats.currentArmor;

        if (prevArmor > 0)
        {
            if (pierceArmor)
            {
                float hpDamage = rawDamage * 0.2f;
                runtimeStats.currentHp = Mathf.Max(0, runtimeStats.currentHp - Mathf.RoundToInt(hpDamage));
            }

            runtimeStats.currentArmor = Mathf.Max(0, prevArmor - Mathf.RoundToInt(rawDamage));
            Debug.Log($"{blueprint.unitName} получил урон по броне. Остаток брони: {runtimeStats.currentArmor}, HP: {runtimeStats.currentHp}");
        }
        else
        {
            runtimeStats.currentHp = Mathf.Max(0, runtimeStats.currentHp - Mathf.RoundToInt(rawDamage));
            Debug.Log($"{blueprint.unitName} получил чистый урон {rawDamage:F1}. Остаток HP: {runtimeStats.currentHp}");
        }

        int actualArmorDamage = prevArmor - runtimeStats.currentArmor;
        int actualHpDamage = prevHp - runtimeStats.currentHp;

        if (actualArmorDamage > 0 && actualHpDamage > 0)
        {
            DamagePopup.Create(transform.position, actualArmorDamage, isArmorDamage: true, xOffset: -0.3f);
            DamagePopup.Create(transform.position, actualHpDamage, isArmorDamage: false, xOffset: 0.3f);
        }
        else if (actualArmorDamage > 0)
        {
            DamagePopup.Create(transform.position, actualArmorDamage, isArmorDamage: true);
        }
        else if (actualHpDamage > 0)
        {
            DamagePopup.Create(transform.position, actualHpDamage, isArmorDamage: false);
        }

        if (hitFeedbackCoroutine != null)
        {
            StopCoroutine(hitFeedbackCoroutine);
        }
        hitFeedbackCoroutine = StartCoroutine(PlayHitFeedbackCoroutine());

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.UpdateStatsDisplay();
        }

        if (runtimeStats.currentHp <= 0)
        {
            Die();
        }
    }

    #endregion

    #region Эффект получения урона

    private Coroutine hitFeedbackCoroutine;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private IEnumerator PlayHitFeedbackCoroutine()
    {
        if (currentVisualInstance == null) yield break;
        Renderer[] renderers = currentVisualInstance.GetComponentsInChildren<Renderer>();
        if (renderers == null || renderers.Length == 0) yield break;
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        Color flashColor = new Color(1f, 0.22f, 0.22f, 1f);
        mpb.SetColor(BaseColorId, flashColor);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) renderers[i].SetPropertyBlock(mpb);
        }
        yield return new WaitForSeconds(0.15f);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) renderers[i].SetPropertyBlock(null);
        }
        hitFeedbackCoroutine = null;
    }

    #endregion

    #region Поиск пути и движение

    public Dictionary<Vector2Int, int> GetReachableCells()
    {
        Dictionary<Vector2Int, int> costMap;
        GetReachableCellsWithPath(out costMap);
        return costMap;
    }

    public Dictionary<Vector2Int, Vector2Int> GetReachableCellsWithPath(out Dictionary<Vector2Int, int> costMap)
    {
        costMap = new Dictionary<Vector2Int, int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();

        if (isDead || isPinnedThisTurn) return cameFrom;

        Queue<Vector2Int> frontier = new Queue<Vector2Int>();

        frontier.Enqueue(gridPosition);
        costMap[gridPosition] = 0;

        while(frontier.Count > 0)
        {
            Vector2Int current = frontier.Dequeue();
            int currentCost = costMap[current];

            foreach(Vector2Int neighbor in GetNeighbors(current))
            {
                MapGenerator.CellData neighborCell = mapGenerator.GetCell(neighbor);

                if (!neighborCell.isWalkable) continue;

                if (TurnManager.Instance != null && TurnManager.Instance.IsCellOccupiedByAliveUnit(neighbor))
                {
                    continue;
                }

                MapGenerator.CellData currentCell = mapGenerator.GetCell(current);
                int heightDiff = Mathf.Abs(neighborCell.heightLevel - currentCell.heightLevel);

                if (heightDiff >= 2) continue;

                int moveCost = (heightDiff == 1) ? 2 : 1;
                int newCost = currentCost + moveCost;

                if(newCost <= runtimeStats.currentAp)
                {
                    if(!costMap.ContainsKey(neighbor) || newCost < costMap[neighbor])
                    {
                        costMap[neighbor] = newCost;
                        cameFrom[neighbor] = current;
                        frontier.Enqueue(neighbor);
                    }
                }
            }
        }

        return cameFrom;
    }

    public List<Vector2Int> BuildPathToTarget(Vector2Int target, Dictionary<Vector2Int, Vector2Int> cameFrom)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        if(!cameFrom.ContainsKey(target) && target != gridPosition)
            return path;

        Vector2Int current = target;
        while(current != gridPosition)
        {
            path.Add(current);
            current = cameFrom[current];
        }
        path.Reverse();
        return path;
    }

    public void MoveTo(List<Vector2Int> path)
    {
        if (isDead || isMoving || isPinnedThisTurn || path == null || path.Count == 0) return;
        isMoving = true;
        StartCoroutine(FolowPathCoroutine(path));
    }

    public bool IsMeleeUnit()
    {
        if (isDead || blueprint == null || blueprint.classData == null) return false;
        UnitClass uc = blueprint.classData.classType;
        if (uc == UnitClass.Swordsman || uc == UnitClass.Spearman) return true;

        if (uc != UnitClass.Archer && uc != UnitClass.Necromancer && blueprint.classData.classAbilities != null)
        {
            foreach (var ab in blueprint.classData.classAbilities)
            {
                if (ab != null && ab.range == 1 && !ab.targetsGround && !ab.targetsCorpse)
                    return true;
            }
        }
        return false;
    }

    private AbilityData GetMeleeOpportunityAbility()
    {
        if (blueprint == null || blueprint.classData == null || blueprint.classData.classAbilities == null)
            return null;

        AbilityData best = null;
        foreach (var ab in blueprint.classData.classAbilities)
        {
            if (ab != null && ab.range == 1 && !ab.targetsGround && !ab.targetsCorpse)
            {
                if (best == null || ab.valueMultiplier > best.valueMultiplier)
                {
                    best = ab;
                }
            }
        }
        return best;
    }

    private int GetHexDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Max(
            Mathf.Abs(a.x - b.x),
            Mathf.Abs(a.y - b.y),
            Mathf.Abs((a.x + a.y) - (b.x + b.y))
        );
    }

    public IEnumerator ExecuteOpportunityStrikeCoroutine(Unit target, System.Action<bool> onResult)
    {
        if (isDead || target == null || target.isDead)
        {
            isAttacking = false;
            onResult?.Invoke(false);
            yield break;
        }

        isAttacking = true;
        DamagePopup.CreateText(transform.position, "ПЕРЕХВАТ", new Color(1f, 0.55f, 0.1f, 1f), 5.5f);

        yield return StartCoroutine(RotateTowardsCoroutine(target.transform.position, 0.2f));

        float windup = 0.35f;
        float recover = 0.35f;
        if (HasAnimator())
        {
            PlayAnimation("Attack");
            float clipLen = GetAnimationLength("Attack", 0.9f);
            windup = clipLen * 0.4f;
            recover = clipLen * 0.5f;
        }

        yield return new WaitForSeconds(windup);

        if (isDead || target == null || target.isDead)
        {
            isAttacking = false;
            onResult?.Invoke(false);
            yield break;
        }

        int hitChance = Mathf.Clamp((int)(runtimeStats.Accuracy.Value - target.runtimeStats.Evasion.Value), 10, 95);
        int roll = Random.Range(0, 100);
        bool hit = (roll <= hitChance);

        if (!hit)
        {
            target.ShowMiss(this);
            Debug.Log($"[Зона покрытия] {blueprint.unitName} попытался перехватить {target.blueprint.unitName}, но ПРОМАХНУЛСЯ (Шанс: {hitChance}%, Бросок: {roll}). Отступление удалось!");
        }
        else
        {
            AbilityData meleeAb = GetMeleeOpportunityAbility();
            float mult = meleeAb != null ? meleeAb.valueMultiplier : 1.0f;
            float rawDamage = Random.Range(runtimeStats.MinDamage.Value, runtimeStats.MaxDamage.Value + 1) * mult;
            target.TakeDamage(rawDamage, pierceArmor: true, playHitSound: true);
            if (!target.isDead)
            {
                DamagePopup.CreateText(target.transform.position + Vector3.up * 0.55f, "ОСТАНОВЛЕН!", new Color(1f, 0.3f, 0.25f, 1f), 5.2f);
            }
            Debug.Log($"[Зона покрытия] {blueprint.unitName} перехватил {target.blueprint.unitName} и остановил отступление! Урон: {rawDamage:F1}");
        }

        yield return new WaitForSeconds(recover);
        isAttacking = false;
        onResult?.Invoke(hit);
    }

    private IEnumerator FolowPathCoroutine(List<Vector2Int> path)
    {
        isMoving = true;

        foreach(Vector2Int targetCoords in path)
        {
            if (isDead)
            {
                isMoving = false;
                yield break;
            }

            // Проверка зоны покрытия при попытке отойти от врага ближнего боя (дистанция 1 -> > 1)
            Unit[] allUnits = FindObjectsByType<Unit>(FindObjectsSortMode.None);

            int myHeight = mapGenerator != null ? mapGenerator.GetCell(gridPosition).heightLevel : 0;
            foreach (Unit other in allUnits)
            {
                if (other == null || other == this || other.isDead || other.team == team) continue;
                if (!other.IsMeleeUnit()) continue;

                int distNow = GetHexDistance(gridPosition, other.gridPosition);
                int distNext = GetHexDistance(targetCoords, other.gridPosition);
                if (distNow == 1 && distNext > 1)
                {
                    int otherHeight = mapGenerator != null ? mapGenerator.GetCell(other.gridPosition).heightLevel : 0;
                    if (Mathf.Abs(myHeight - otherHeight) > 1) continue;

                    float interceptRoll = Random.value;
                    if (interceptRoll <= other.zoneOfControlInterceptChance)
                    {
                        bool strikeFinished = false;
                        bool wasHit = false;
                        other.StartCoroutine(other.ExecuteOpportunityStrikeCoroutine(this, result =>
                        {
                            wasHit = result;
                            strikeFinished = true;
                        }));

                        while (!strikeFinished && other != null && !other.isDead && !isDead)
                        {
                            yield return null;
                        }

                        if (other != null && other.isAttacking && (!strikeFinished || other.isDead))
                        {
                            other.isAttacking = false;
                        }

                        if (wasHit || isDead)
                        {
                            isPinnedThisTurn = true;
                            isMoving = false;
                            yield break;
                        }
                        else
                        {
                            // Промах перехватчика — юниту удаётся сбежать
                            break;
                        }
                    }
                    else
                    {
                        Debug.Log($"[Зона покрытия] {other.blueprint.unitName} не успел перехватить {blueprint.unitName} при отступлении (Шанс: {Mathf.RoundToInt(other.zoneOfControlInterceptChance * 100)}%, Бросок: {Mathf.RoundToInt(interceptRoll * 100)}%).");
                    }
                }
            }

            MapGenerator.CellData currentCell = mapGenerator.GetCell(gridPosition);
            MapGenerator.CellData nextCell = mapGenerator.GetCell(targetCoords);

            int heightDiff = Mathf.Abs(nextCell.heightLevel - currentCell.heightLevel);
            int stepCost = (heightDiff == 1) ? 2 : 1;

            Vector3 targetPos = GetExactSurfacePosition(nextCell.worldPosition);

            Vector3 lookDir = (targetPos - transform.position);
            lookDir.y = 0;
            if (lookDir != Vector3.zero) transform.rotation = Quaternion.LookRotation(lookDir);

            float t = 0f;
            Vector3 startPos = transform.position;

            while(t < 1f)
            {
                t += Time.deltaTime * moveSpeed;
                Vector3 currentPos = Vector3.Lerp(startPos, targetPos, t);

                if(heightDiff > 0)
                {
                    float arc = Mathf.Sin(t * Mathf.PI) * jumpHeight;
                    currentPos.y += arc;
                }

                transform.position = currentPos;
                yield return null;
            }

            transform.position = targetPos;
            gridPosition = targetCoords;
            runtimeStats.currentAp -= stepCost;

        }

        isMoving = false;
    }

    private Vector3 GetExactSurfacePosition(Vector3 cellWorldPosition)
    {
        return cellWorldPosition + Vector3.up * 0.5f;
    }

    private List<Vector2Int> GetNeighbors(Vector2Int axial)
    {
        List<Vector2Int> neighbors = new List<Vector2Int>();
        Vector2Int[] directions = new Vector2Int[]
        {
            new Vector2Int(1, 0),
            new Vector2Int(1, -1),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, 1),
        };

        foreach (var dir in directions)
        {
            neighbors.Add(axial + dir);
        }
        return neighbors;
    }

    #endregion

    #region Cпособности

    public bool HasAnimator()
    {
        if (unitAnimator == null && currentVisualInstance != null)
        {
            unitAnimator = currentVisualInstance.GetComponentInChildren<Animator>();
        }
        return unitAnimator != null && unitAnimator.runtimeAnimatorController != null;
    }

    public void PlayAnimation(string triggerName)
    {
        if (HasAnimator())
        {
            foreach (var param in unitAnimator.parameters)
            {
                if (param.name == triggerName)
                {
                    unitAnimator.ResetTrigger(triggerName);
                    unitAnimator.SetTrigger(triggerName);
                    return;
                }
            }
        }
    }

    public float GetAnimationLength(string clipNameOrTrigger, float fallbackDuration = 0.5f)
    {
        if (!HasAnimator()) return fallbackDuration;

        var clips = unitAnimator.runtimeAnimatorController.animationClips;
        if (clips != null)
        {
            foreach (var clip in clips)
            {
                if (clip != null && clip.name.IndexOf(clipNameOrTrigger, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return clip.length;
                }
            }
        }
        return fallbackDuration;
    }

    public List<AbilityData> GetAvailableAbilities()
    {
        var list = new List<AbilityData>();
        if (blueprint != null && blueprint.classData != null && blueprint.classData.classAbilities != null)
        {
            foreach (var ab in blueprint.classData.classAbilities)
            {
                if (ab != null && !list.Contains(ab))
                {
                    list.Add(ab);
                }
            }
        }

        if (team == UnitTeam.Player && blueprint != null && blueprint.classData != null && blueprint.classData.classType == UnitClass.Necromancer)
        {
            var unlocked = MetaProgressionManager.GetUnlockedNecromancerSpells();
            foreach (var spell in unlocked)
            {
                if (spell != null && !list.Contains(spell))
                {
                    list.Add(spell);
                }
            }
        }

        return list;
    }

    public string GetAbilityAnimationTrigger(AbilityData ability)
    {
        if (ability == null) return "Attack";

        // Способность щита / защиты копейщика (Стена щитов)
        if (ability is ShieldWallAbilitiy ||
            ability.abilityName.IndexOf("щит", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            ability.abilityName.IndexOf("shield", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "Shield";
        }

        // Тёмные магические способности некроманта (высасывание жизни, проклятие, волна тьмы)
        if (ability is LifeDrainAbility ||
            ability is WeaknessCurseAbility ||
            ability is DarkWaveAbility ||
            ability.abilityName.IndexOf("высасыван", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            ability.abilityName.IndexOf("проклят", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            ability.abilityName.IndexOf("волна тьм", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            ability.abilityName.IndexOf("drain", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "HealAttack";
        }

        // Способность воскрешения мертвых некроманта
        if (ability is ResurrectAbility ||
            ability.abilityName.IndexOf("воскреш", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            ability.abilityName.IndexOf("resurrect", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "Resurrect";
        }

        // Способности исцеления / молитвы мечника / тёмного восстановления
        if (ability is PrayAbility ||
            ability is BossCommanderHealAbility ||
            ability is DarkMendAbility ||
            ability.abilityName.IndexOf("молитв", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            ability.abilityName.IndexOf("исцелен", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            ability.abilityName.IndexOf("восстановлен", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            ability.abilityName.IndexOf("стойкост", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            ability.abilityName.IndexOf("heal", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            ability.abilityName.IndexOf("pray", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "Heal";
        }

        if (ability.range == 0)
        {
            return "Heal";
        }

        return "Attack";
    }

    /// <summary>
    /// Плавный разворот юнита к целевой точке в мировых координатах перед атакой.
    /// Скорость подобрана так, чтобы разворот происходил живо, но был отчетливо заметен игроку (~0.28 сек на 180 градусов).
    /// При ускорении времени (Space) поворот ускоряется синхронно с Time.timeScale.
    /// </summary>
    public IEnumerator RotateTowardsCoroutine(Vector3 targetWorldPos, float baseDuration = 0.28f)
    {
        Vector3 dir = targetWorldPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) yield break;

        Quaternion startRot = transform.rotation;
        Quaternion targetRot = Quaternion.LookRotation(dir);

        float angle = Quaternion.Angle(startRot, targetRot);
        if (angle < 4f)
        {
            transform.rotation = targetRot;
            yield break;
        }

        // Длительность зависит от угла поворота (от 0.1 сек для малых доворотов до baseDuration на 180 градусов)
        float duration = Mathf.Clamp(baseDuration * (angle / 180f), 0.1f, baseDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }

        transform.rotation = targetRot;
    }

    #region Логика анимации и выстрела лучника

    public bool IsArcher()
    {
        if (blueprint != null && blueprint.classData != null && blueprint.classData.classType == UnitClass.Archer)
            return true;
        if (blueprint != null && (blueprint.unitName.IndexOf("лучник", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  blueprint.unitName.IndexOf("archer", System.StringComparison.OrdinalIgnoreCase) >= 0))
            return true;
        return false;
    }

    public Renderer GetHandArrowRenderer()
    {
        if (currentVisualInstance == null) return null;
        Transform[] allChildren = currentVisualInstance.GetComponentsInChildren<Transform>(true);
        foreach (var t in allChildren)
        {
            if (t.name.Equals("Arrow", System.StringComparison.OrdinalIgnoreCase))
            {
                Renderer r = t.GetComponent<Renderer>();
                if (r != null) return r;
            }
        }
        return null;
    }

    public Transform GetBowstringTransform()
    {
        if (currentVisualInstance == null) return null;
        Transform[] allChildren = currentVisualInstance.GetComponentsInChildren<Transform>(true);
        foreach (var t in allChildren)
        {
            if (t.name.IndexOf("Bowstring", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return t;
            }
        }
        return null;
    }

    private IEnumerator ExecuteArcherShotRoutine(Vector3 targetPos, System.Action onImpact)
    {
        PlayAnimation("Attack");
        BattleAudioManager.Instance?.PlayPulledTitiva();

        // Ждем момент спуска тетивы (кадр 70 при 24fps = 2.917с)
        yield return new WaitForSeconds(2.917f);

        // Останавливаем анимацию на моменте выстрела
        if (unitAnimator != null) unitAnimator.speed = 0f;

        // Скрываем стрелу в руке / луке
        Renderer handArrow = GetHandArrowRenderer();
        if (handArrow != null) handArrow.enabled = false;

        // Звук выстрела стрелы
        BattleAudioManager.Instance?.PlayArrowShot();

        // Точка вылета стрелы (тетива лука или позиция перед лучником)
        Transform bowstring = GetBowstringTransform();
        Vector3 spawnPos = bowstring != null ? bowstring.position : (transform.position + Vector3.up * 1.0f + transform.forward * 0.3f);

        // Спавним летящую стрелу по параболической дуге
        GameObject projPrefab = arrowProjectilePrefab != null ? arrowProjectilePrefab : Resources.Load<GameObject>("ArrowProjectile");
        if (projPrefab != null)
        {
            GameObject projObj = Instantiate(projPrefab, spawnPos, Quaternion.identity);
            ArrowProjectile proj = projObj.GetComponent<ArrowProjectile>();

            bool hitOccurred = false;
            proj.Launch(spawnPos, targetPos, () =>
            {
                try
                {
                    onImpact?.Invoke();
                }
                finally
                {
                    hitOccurred = true;
                }
            });

            // Ждем завершения полета стрелы и попадания
            while (!hitOccurred) yield return null;
        }
        else
        {
            onImpact?.Invoke();
        }

        // После попадания стрелы возобновляем анимацию лучника
        if (unitAnimator != null) unitAnimator.speed = 1f;

        // Ждем, пока рука потянется к колчану (кадр 95 при 24fps = ~1.04с после спуска)
        yield return new WaitForSeconds(1.04f);

        // В момент взятия стрелы из колчана снова делаем стрелу в руке видимой
        if (handArrow != null) handArrow.enabled = true;

        // Дожидаемся возвращения лучника в исходную боевую стойку (оставшиеся ~1.0с)
        yield return new WaitForSeconds(1.00f);
    }

    #endregion

    /// <summary>
    /// Корутина применения способности по одиночной цели (другому юниту).
    /// </summary>
    public IEnumerator ExecuteAbilityOnTargetRoutine(Unit targetUnit, AbilityData ability, System.Action onComplete = null)
    {
        if (isDead || ability == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        isAttacking = true;

        // Если цель — другой юнит и способность направленная (range > 0), плавно поворачиваемся к врагу лицом
        if (targetUnit != null && targetUnit != this && ability.range > 0)
        {
            yield return StartCoroutine(RotateTowardsCoroutine(targetUnit.transform.position));
        }

        runtimeStats.currentAp -= ability.apCost;

        bool isArcher = IsArcher();
        if (isArcher && HasAnimator())
        {
            Vector3 targetPos = targetUnit != null 
                ? (targetUnit.transform.position + Vector3.up * 0.9f) 
                : (transform.position + transform.forward * 3f);

            yield return StartCoroutine(ExecuteArcherShotRoutine(targetPos, () =>
            {
                ability.Execute(this, targetUnit);
            }));
        }
        else
        {
            // Проигрывание анимации ближнего боя / исцеления / защиты
            string animTrigger = GetAbilityAnimationTrigger(ability);
            if (HasAnimator() && !string.IsNullOrEmpty(animTrigger))
            {
                PlayAnimation(animTrigger);
                float clipLen = GetAnimationLength(animTrigger, 1.2f);
                yield return new WaitForSeconds(clipLen * 0.4f);
                ability.Execute(this, targetUnit);
                yield return new WaitForSeconds(clipLen * 0.6f);
            }
            else
            {
                ability.Execute(this, targetUnit);
            }
        }

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.UpdateStatsDisplay();
        }

        isAttacking = false;
        onComplete?.Invoke();
    }

    /// <summary>
    /// Корутина применения способности по области / клетке карты (например, Град стрел / AreaShot).
    /// </summary>
    public IEnumerator ExecuteAbilityOnCellRoutine(Vector2Int targetCell, MapGenerator mapGen, AbilityData ability, System.Action onComplete = null)
    {
        if (isDead || ability == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        isAttacking = true;

        Vector3 cellWorldPos = (mapGen != null && mapGen.AllGridCells != null && mapGen.AllGridCells.ContainsKey(targetCell)) 
            ? mapGen.GetCell(targetCell).worldPosition 
            : transform.position + transform.forward * 3f;

        yield return StartCoroutine(RotateTowardsCoroutine(cellWorldPos));

        runtimeStats.currentAp -= ability.apCost;

        bool isArcher = IsArcher();
        if (isArcher && HasAnimator())
        {
            Vector3 targetPos = cellWorldPos + Vector3.up * 0.2f;

            yield return StartCoroutine(ExecuteArcherShotRoutine(targetPos, () =>
            {
                ability.ExecuteOnCell(this, targetCell, mapGen);
            }));
        }
        else
        {
            string animTrigger = GetAbilityAnimationTrigger(ability);
            if (HasAnimator() && !string.IsNullOrEmpty(animTrigger))
            {
                PlayAnimation(animTrigger);
                float clipLen = GetAnimationLength(animTrigger, 1.2f);
                yield return new WaitForSeconds(clipLen * 0.4f);
                ability.ExecuteOnCell(this, targetCell, mapGen);
                yield return new WaitForSeconds(clipLen * 0.6f);
            }
            else
            {
                ability.ExecuteOnCell(this, targetCell, mapGen);
            }
        }

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.UpdateStatsDisplay();
        }

        isAttacking = false;
        onComplete?.Invoke();
    }

    /// <summary>
    /// Корутина ритуала воскрешения трупа врага: поворот к трупу, трата всех AP, ритуальная анимация, замена трупа на союзника.
    /// </summary>
    public IEnumerator ExecuteResurrectRoutine(Unit deadEnemy, AbilityData ability, System.Action onComplete = null)
    {
        if (isDead || ability == null || deadEnemy == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        isAttacking = true;

        // Поворот лицом к воскрешаемому трупу
        yield return StartCoroutine(RotateTowardsCoroutine(deadEnemy.transform.position));

        // Способность использует ВСЮ AP некроманта
        runtimeStats.currentAp = 0;
        BattleAudioManager.Instance?.PlayResurrectionSound();

        string animTrigger = GetAbilityAnimationTrigger(ability);
        if (HasAnimator() && !string.IsNullOrEmpty(animTrigger))
        {
            PlayAnimation(animTrigger);
            float clipLen = GetAnimationLength(animTrigger, 2.5f);

            // Ждем кульминации ритуала (~50% длительности: посох и руки воздеты к небу)
            yield return new WaitForSeconds(clipLen * 0.5f);

            ability.Execute(this, deadEnemy);

            // Опускание посоха и завершение анимации (оставшиеся 50%)
            yield return new WaitForSeconds(clipLen * 0.5f);
        }
        else
        {
            ability.Execute(this, deadEnemy);
        }

        if (UnitHUDManager.Instance != null)
        {
            UnitHUDManager.Instance.UpdateStatsDisplay();
        }

        isAttacking = false;
        onComplete?.Invoke();
    }

    public void UseAbilityOnTarget(Unit targetUnit, AbilityData ability, System.Action onComplete = null)
    {
        if (isDead || isAttacking || isMoving) return;

        if (runtimeStats.currentAp < ability.apCost)
        {
            Debug.Log("Недостаточно Очков Действия (AP)!");
            return;
        }

        StartCoroutine(ExecuteAbilityOnTargetRoutine(targetUnit, ability, onComplete));
    }

    #endregion

    private void OnDisable()
    {
        isAttacking = false;
        isMoving = false;
        if (unitAnimator != null) unitAnimator.speed = 1f;
        Renderer handArrow = GetHandArrowRenderer();
        if (handArrow != null) handArrow.enabled = true;
    }

    #region Смерть

    public void Die()
    {
        if (isDead) return;
        isDead = true;

        if (unitAnimator != null) unitAnimator.speed = 1f;
        Renderer handArrow = GetHandArrowRenderer();
        if (handArrow != null) handArrow.enabled = true;

        if (teamRingObj != null)
        {
            Destroy(teamRingObj);
        }

        // За каждого убитого врага игрок получает Души (обычный враг +1, босс +5)
        if (team == UnitTeam.Enemy)
        {
            int soulReward = IsBoss() ? 5 : 1;
            MetaProgressionManager.AddSouls(soulReward);
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.soulsEarnedThisBattle += soulReward;
            }
            string soulWord = soulReward == 1 ? "+1 Душа" : $"+{soulReward} Душ";
            DamagePopup.CreateText(transform.position + Vector3.up * 0.4f, soulWord, new Color(0.32f, 0.95f, 0.8f, 1f), 4.8f);
        }

        // Если погиб боец игрока — навсегда удаляем его из ростера армии
        if (team == UnitTeam.Player && blueprint != null && !blueprint.unitName.Contains("Некромант"))
        {
            int idx = -1;
            if (!string.IsNullOrEmpty(squadUnitUid))
            {
                idx = SquadManager.ArmyRoster.FindIndex(su => su != null && su.uid == squadUnitUid);
            }
            if (idx < 0)
            {
                // Запасной поиск по выбранному в бой юниту с тем же чертежом
                idx = SquadManager.ArmyRoster.FindIndex(su => su != null && su.isSelectedForBattle && su.blueprint == blueprint);
            }
            if (idx >= 0)
            {
                string deadName = SquadManager.ArmyRoster[idx].blueprint != null ? SquadManager.ArmyRoster[idx].blueprint.unitName : blueprint.unitName;
                Debug.Log($"[Unit.Die] Боец {deadName} (UID: {SquadManager.ArmyRoster[idx].uid}) погиб в бою и навсегда удален из ростера армии!");
                SquadManager.ArmyRoster.RemoveAt(idx);
            }
        }

        if (runtimeStats != null)
        {
            runtimeStats.currentAp = 0;
        }

        if (UnitSelectionController.Instance != null)
        {
            UnitSelectionController.Instance.CheckAndDeselectDeadUnit(this);
        }

        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.allUnits.Remove(this);

            if (!TurnManager.Instance.deadBodies.Contains(this))
            {
                TurnManager.Instance.deadBodies.Add(this);
            }

            TurnManager.Instance.CheckBattleEndCondition();
        }

        Collider[] allCols = GetComponentsInChildren<Collider>();
        foreach (var col in allCols)
        {
            col.enabled = false;
        }

        transform.Rotate(-90f, 0f, 0f);
    }

    #endregion

    #region Перемещение без траты AP(для фазы расстановки)

    public void SetGridPosition(Vector2Int newCoords)
    {
        gridPosition = newCoords;
        if (mapGenerator != null && mapGenerator.AllGridCells.ContainsKey(newCoords))
        {
            MapGenerator.CellData cell = mapGenerator.GetCell(newCoords);
            transform.position = GetExactSurfacePosition(cell.worldPosition);
        }
    }

    #endregion

}
