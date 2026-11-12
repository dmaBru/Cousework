using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BorderFogMesh : MonoBehaviour
{
    [Header("Материал тумана")]
    public Material fogMaterial;

    [Header("Размеры квадратного тумана")]
    [Tooltip("Ширина (X) и длина (Z) внутренней границы (кромка острова)")]
    public Vector2 innerSize = new Vector2(38f, 38f);

    [Tooltip("Ширина (X) и длина (Z) внешней стены вдали")]
    public Vector2 outerSize = new Vector2(85f, 85f);

    [Tooltip("Высота стены тумана (12-15м полностью перекрывают обзор в пустоту)")]
    public float wallHeight = 14f;

    [Tooltip("Высота начала тумана у земли")]
    public float groundY = 0.2f;

    [Header("Детализация")]
    [Range(4, 32)]
    public int segmentsPerSide = 16;
    [Range(2, 8)]
    public int rings = 5;

    private void Start()
    {
        GenerateFogRing();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Автоматически обновляет сетку в редакторе при изменении параметров
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null) GenerateFogRing();
        };
    }
#endif

    [ContextMenu("Сгенерировать квадратный туман")]
    public void GenerateFogRing()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        MeshRenderer mr = GetComponent<MeshRenderer>();

        if (fogMaterial != null)
        {
            mr.sharedMaterial = fogMaterial;
        }

        Mesh mesh = new Mesh();
        mesh.name = "BorderFogSquare";

        int totalPerimeterPoints = segmentsPerSide * 4;
        int vertCount = rings * (totalPerimeterPoints + 1);
        int triCount = (rings - 1) * totalPerimeterPoints * 6;

        Vector3[] vertices = new Vector3[vertCount];
        Color[] colors = new Color[vertCount];
        int[] triangles = new int[triCount];

        for (int r = 0; r < rings; r++)
        {
            float t = (float)r / (rings - 1);
            // Плавный подъем стены ввысь
            float y = Mathf.Lerp(groundY, wallHeight, Mathf.Pow(t, 1.3f));

            for (int s = 0; s <= totalPerimeterPoints; s++)
            {
                float normP = (float)(s % totalPerimeterPoints) / totalPerimeterPoints;
                Vector2 innerP = GetRectPoint(normP, innerSize);
                Vector2 outerP = GetRectPoint(normP, outerSize);

                Vector2 pt = Vector2.Lerp(innerP, outerP, t);
                int idx = r * (totalPerimeterPoints + 1) + s;

                vertices[idx] = new Vector3(pt.x, y, pt.y);
                // В альфу вершины пишем прогресс от края к внешней стене
                colors[idx] = new Color(1f, 1f, 1f, t);
            }
        }

        // Построение полигонов
        int triIdx = 0;
        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < totalPerimeterPoints; s++)
            {
                int i0 = r * (totalPerimeterPoints + 1) + s;
                int i1 = r * (totalPerimeterPoints + 1) + (s + 1);
                int i2 = (r + 1) * (totalPerimeterPoints + 1) + s;
                int i3 = (r + 1) * (totalPerimeterPoints + 1) + (s + 1);

                triangles[triIdx++] = i0;
                triangles[triIdx++] = i1;
                triangles[triIdx++] = i2;

                triangles[triIdx++] = i1;
                triangles[triIdx++] = i3;
                triangles[triIdx++] = i2;
            }
        }

        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();

        mf.sharedMesh = mesh;
    }

    private Vector2 GetRectPoint(float normPerimeter, Vector2 size)
    {
        float halfW = size.x * 0.5f;
        float halfH = size.y * 0.5f;
        float p = normPerimeter * 4f; // 4 стороны прямоугольника

        if (p < 1f)
        {
            // Нижняя сторона
            return new Vector2(Mathf.Lerp(-halfW, halfW, p), -halfH);
        }
        else if (p < 2f)
        {
            // Правая сторона
            return new Vector2(halfW, Mathf.Lerp(-halfH, halfH, p - 1f));
        }
        else if (p < 3f)
        {
            // Верхняя сторона
            return new Vector2(Mathf.Lerp(halfW, -halfW, p - 2f), halfH);
        }
        else
        {
            // Левая сторона
            return new Vector2(-halfW, Mathf.Lerp(halfH, -halfH, p - 3f));
        }
    }
}