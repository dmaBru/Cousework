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

    [Header("Состояние смерти")]
    public bool isDead = false;

    private MapGenerator mapGenerator;
    private GameObject currentVisualInstance;
    public bool isMoving { get; private set; } = false;
    public bool isAttacking { get; private set; } = false;

    public void Initialize(UnitBlueprint data, Vector2Int startCoords, MapGenerator map)
    {
        blueprint = data;
        gridPosition = startCoords;
        mapGenerator = map;

        runtimeStats = blueprint.CreateRuntimeStatus();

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

    public void CreateTeamRing()
    {
        if (teamRingObj != null) Destroy(teamRingObj);

        teamRingObj = new GameObject("TeamRing");
        teamRingObj.transform.SetParent(transform, false);
        teamRingObj.transform.localPosition = new Vector3(0f, 0.05f, 0f);

        LineRenderer lr = teamRingObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = 32;
        lr.startWidth = 0.07f;
        lr.endWidth = 0.07f;

        float radius = 0.6f;
        Vector3[] points = new Vector3[32];
        for (int i = 0; i < 32; i++)
        {
            float angle = i * Mathf.PI * 2f / 32;
            points[i] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }
        lr.SetPositions(points);

        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("Sprites/Default");
        Material mat = new Material(s);

        Color ringColor = (team == UnitTeam.Player) 
            ? new Color(0.15f, 0.95f, 0.45f, 0.85f)   // Изумрудно-зеленый (Союзник)
            : new Color(1f, 0.22f, 0.22f, 0.85f);     // Алый (Враг)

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
        }
    }

    public void StartTurn()
    {
        if (isDead) return;
        runtimeStats.currentAp = (int)runtimeStats.ActionPoints.Value;
        runtimeStats.Evasion.RemoveModifierFromSource("ShieldWall");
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

    public void ShowMiss()
    {
        DamagePopup.CreateText(transform.position, "ПРОМАХ!", new Color(0.85f, 0.9f, 1f, 1f));
    }

    public void TakeDamage(float rawDamage, bool pierceArmor = true)
    {
        if (isDead) return;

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

        StartCoroutine(PlayHitFeedbackCoroutine());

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

        if (isDead) return cameFrom;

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
        if(isDead || isMoving || path == null || path.Count == 0) return;
        StartCoroutine(FolowPathCoroutine(path));
    }

    private IEnumerator FolowPathCoroutine(List<Vector2Int> path)
    {
        isMoving = true;

        foreach(Vector2Int targetCoords in path)
        {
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

    /// <summary>
    /// Корутина применения способности: юнит сначала плавно поворачивается лицом к врагу, и только затем наносится удар.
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

        ability.Execute(this, targetUnit);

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

    #region Смерть

    public void Die()
    {
        if (isDead) return;
        isDead = true;

        if (teamRingObj != null)
        {
            Destroy(teamRingObj);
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
