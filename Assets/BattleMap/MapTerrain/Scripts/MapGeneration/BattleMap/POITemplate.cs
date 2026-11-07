using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class POITemplate : MonoBehaviour
{
    [SerializeField]
    public string poiName = "Имя структуры";
    public bool flattenTerrain = true;

    [Header("Геометрия карты")]
    public float hexRadius = 1.0f;
    public bool isFlatTopped = true;

    [Header("Сетка ячеек")]
    public List<StructHexData> hexPattern = new List<StructHexData>();

    private void OnDrawGizmos()
    {
        if(hexPattern == null || hexPattern.Count == 0) return;

        foreach(var hex in hexPattern)
        {
            Vector3 localPos = OffsetToLocalWorld(hex.offset, hex.heightOffset);
            Vector3 worldCenter = transform.position + localPos;

            Gizmos.color = hex.isWalkable ? new Color(0f, 1f, 0f, 0.5f) : new Color(1f, 0f, 0f, 0.7f);
            DrawHexGizmo(worldCenter, hexRadius, isFlatTopped);

            #if UNITY_EDITOR
            GUIStyle style = new GUIStyle();
            style.normal.textColor = hex.isWalkable ? Color.green : Color.red;
            style.fontSize = 11;
            style.fontStyle = FontStyle.Bold;

            Handles.Label(worldCenter + Vector3.up * 0.2f, $"({hex.offset.x},{hex.offset.y})", style);
            #endif
        }
    }

    [ContextMenu("Создание 4x4 паттерна сетки")]
    private void Create4x4Pattern()
    {
        hexPattern.Clear();
        for(int q = 0; q < 4; q++)
        {
            for(int r = 0; r < 4; r++)
            {
                StructHexData data = new StructHexData
                {
                    offset = new Vector2Int(q, r),
                    heightOffset = 1,
                    isWalkable = true,
                    propPrefab = null
                };
                hexPattern.Add(data);
            }
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Запечь паттерн")]
    private void BakeFromChildObject()
    {
        if(hexPattern == null || hexPattern.Count == 0)
        {
            Debug.LogWarning("Создай сразу сетку");
            return;
        }

        foreach(var hex in hexPattern)
        {
            hex.isWalkable = true;
            hex.propPrefab = null;
        }

        for(int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);

            GameObject prefabSource = PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
            GameObject prefabToAssign = prefabSource != null ? prefabSource : child.gameObject;

            Vector2Int pivotOffset = LocalWorldToOffset(child.localPosition);
            int blockedCount = 0;

            foreach (var hex in hexPattern)
            {
                Vector3 hexWorldCenter = transform.position + OffsetToLocalWorld(hex.offset, hex.heightOffset);

                if (IsHexOverlappingBounds(hexWorldCenter, child))
                {
                    hex.isWalkable = false;
                    blockedCount++;

                    if (hex.offset == pivotOffset)
                    {
                        hex.propPrefab = prefabToAssign;

                        float hexSurfaceY = OffsetToLocalWorld(hex.offset, hex.heightOffset).y;
                        hex.propYOffset = child.localPosition.y - hexSurfaceY;
                    }
                }
            }

            if (blockedCount > 0 && !hexPattern.Exists(h => !h.isWalkable && h.propPrefab == prefabToAssign))
            {
                StructHexData firstBlocked = hexPattern.Find(h => !h.isWalkable && h.propPrefab == null);
                if (firstBlocked != null) firstBlocked.propPrefab = prefabToAssign;
            }

            Debug.Log($"Объект '{child.name}' заблокировал гексов: {blockedCount}");
        }
    }
#endif

    private bool IsHexOverlappingBounds(Vector3 hexWorldCenter, Transform child)
    {
        List<Vector3> testPoints = new List<Vector3> { hexWorldCenter };
        float innerRadius = hexRadius * 0.3f;

        for (int i = 0; i < 4; i++)
        {
            float angleRad = (60f * i) * Mathf.Deg2Rad;
            testPoints.Add(hexWorldCenter + new Vector3(Mathf.Cos(angleRad) * innerRadius, 0, Mathf.Sin(angleRad) * innerRadius));                       
        }

        MeshFilter meshFilter = child.GetComponentInChildren<MeshFilter>();
        if (meshFilter != null && meshFilter.sharedMesh != null)
        {
            Bounds localBounds = meshFilter.sharedMesh.bounds;

            foreach (var point in testPoints)
            {
                Vector3 localPoint = meshFilter.transform.InverseTransformPoint(point);

                if (Mathf.Abs(localPoint.x - localBounds.center.x) <= localBounds.extents.x &&
                    Mathf.Abs(localPoint.z - localBounds.center.z) <= localBounds.extents.z)
                {
                    return true;
                }
            }
        }

        return false;
    }


    private Vector3 OffsetToLocalWorld(Vector2Int offset, int height)
    {
        float x, z;
        x = hexRadius * 1.5f * offset.x;
        z = hexRadius * Mathf.Sqrt(3f) * (offset.y + offset.x / 2f);

        return new Vector3(x, height * 0.5f, z);
    }

    private Vector2Int LocalWorldToOffset(Vector3 localPos)
    {
        float q = (2f / 3f * localPos.x) / hexRadius;
        float r = (-1f / 3f * localPos.x + Mathf.Sqrt(3f) / 3f * localPos.z) / hexRadius;

        return AxialRound(q, r);
    }

    private Vector2Int AxialRound(float q, float r)
    {
        float s = -q - r;
        int rq = Mathf.RoundToInt(q);
        int rr = Mathf.RoundToInt(r);
        int rs = Mathf.RoundToInt(s);

        float qDiff = Mathf.Abs(rq - q);
        float rDiff = Mathf.Abs(rr - r);
        float sDiff = Mathf.Abs(rs - s);

        if (qDiff > rDiff && qDiff > sDiff)
            rq = -rr - rs;
        else if (rDiff > sDiff)
            rr = -rq - rs;

        return new Vector2Int(rq, rr);
    }

    private void DrawHexGizmo(Vector3 center, float radius, bool flatTopped)
    {
        Vector3[] corners = new Vector3[6];
        for(int i =0;  i < 6; i++)
        {
            float angleDeg = flatTopped ? 60f * i : 60f * i + 30f;
            float angleRad = Mathf.Deg2Rad * angleDeg;
            corners[i] = center + new Vector3(radius * Mathf.Cos(angleRad), 0, radius * Mathf.Sin(angleRad));
        }

        for(int i = 0;  i < 6; i++)
        {
            Gizmos.DrawLine(corners[i], corners[(i +1) % 6]);
        }
    }

}
