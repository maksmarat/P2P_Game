using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshFilter))]
public class FieldOfView : MonoBehaviour
{
    public float viewRadius = 10f;
    [Range(1, 360)]
    public float viewAngle = 360f;
    public float selfLightRadius = 1f;

    public int rayCount = 200; // качество меша
    public LayerMask obstacleMask;

    public Transform viewOrigin; // игрок
    public GameObject plane;

    private Mesh mesh;

    private void Start()
    {
        mesh = new Mesh();
        mesh.name = "View Mesh";
        GetComponent<MeshFilter>().mesh = mesh;
    }

    private void LateUpdate()
    {
        DrawFieldOfView();

        if (Input.GetKeyDown(KeyCode.L)) 
        {
            Destroy(plane);
            Destroy(gameObject);
        }
    }

    void DrawFieldOfView()
    {
        float stepAngle = viewAngle / rayCount;
        float stepAngleCircle = 3600 / rayCount;

        List<Vector3> viewPoints = new List<Vector3>();
        List<Vector3> circlePoints = new List<Vector3>();

        viewPoints.Add(Vector3.zero); // центр для основного меша
        circlePoints.Add(Vector3.zero); // центр круга вокруг персонажа

        // Основной FOV с учётом стен
        for (int i = 0; i <= rayCount; i++)
        {
            float angle = viewOrigin.eulerAngles.y - viewAngle / 2 + stepAngle * i;
            Vector3 dir = DirFromAngle(angle);

            RaycastHit hit;
            Vector3 localHit;

            if (Physics.Raycast(viewOrigin.position, dir, out hit, viewRadius, obstacleMask))
                localHit = transform.InverseTransformPoint(hit.point);
            else
                localHit = transform.InverseTransformPoint(viewOrigin.position + dir * viewRadius);

            viewPoints.Add(localHit);
        }

        // Маленький круг вокруг игрока (без учета стен)
        for (int i = 0; i <= rayCount; i++)
        {
            float angle = stepAngleCircle * i;
            Vector3 dir = DirFromAngle(angle);
            Vector3 localPoint = transform.InverseTransformPoint(viewOrigin.position + dir * selfLightRadius);
            circlePoints.Add(localPoint);
        }

        // Объединение всех точек
        List<Vector3> allVertices = new List<Vector3>();
        allVertices.AddRange(viewPoints);
        allVertices.AddRange(circlePoints);

        int mainCount = viewPoints.Count;
        int circleCount = circlePoints.Count;

        List<int> allTriangles = new List<int>();

        // Треугольники для основного меша
        for (int i = 1; i < mainCount - 1; i++)
        {
            allTriangles.Add(0);
            allTriangles.Add(i);
            allTriangles.Add(i + 1);
        }

        // Треугольники для круга вокруг игрока
        int offset = mainCount;
        for (int i = 1; i < circleCount - 1; i++)
        {
            allTriangles.Add(offset);
            allTriangles.Add(offset + i);
            allTriangles.Add(offset + i + 1);
        }

        // Запись в меш
        mesh.Clear();
        mesh.SetVertices(allVertices);
        mesh.SetTriangles(allTriangles, 0);
        mesh.RecalculateNormals();

        transform.position = new Vector3(viewOrigin.position.x, 0.01f, viewOrigin.position.z);
        transform.rotation = Quaternion.Euler(0, viewOrigin.eulerAngles.y, 0);
    }

    Vector3 DirFromAngle(float angleDegrees)
    {
        float rad = angleDegrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(rad), 0, Mathf.Cos(rad));
    }
}
