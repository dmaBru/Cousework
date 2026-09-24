using UnityEngine;

public class HexGridInput : MonoBehaviour
{
    public MapGenerator mapGenerator;
    public Camera mainCamera;

    private void Start()
    {
        if(mainCamera == null)mainCamera = Camera.main;
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

            if(Physics.Raycast(ray,out RaycastHit hit))
            {
                Vector3 hitPoint = hit.point;
                Vector2Int hexCoords = WorldToAxial(hitPoint, mapGenerator.hexRadius);

                MapGenerator.CellData cell = mapGenerator.GetCell(hexCoords);
                Debug.Log($"Клик по гексу: {hexCoords} | Проходимость: {cell.isWalkable} | Высота: {cell.heightLevel}");
            }
        }
    }

    private Vector2Int WorldToAxial(Vector3 worldPos, float radius)
    {
        float q = (2f / 3f * worldPos.x) / radius;
        float r = (-1f / 3f * worldPos.x + Mathf.Sqrt(3f) / 3f * worldPos.z) / radius;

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

}
