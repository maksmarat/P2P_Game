using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshCollider))]
public class MeshHoleCutter : MonoBehaviour
{
    private Mesh mesh;
    private List<Vector3> vertices;
    private List<int> triangles;
    private NavMeshSurface navMeshSurface;

    void Start()
    {
        navMeshSurface = transform.GetComponent<NavMeshSurface>();
        mesh = GetComponent<MeshFilter>().mesh = Instantiate(GetComponent<MeshFilter>().mesh);
        vertices = new List<Vector3>(mesh.vertices);
        triangles = new List<int>(mesh.triangles);
    }

    public void CutHoleAt(Vector3[] worldHitPoint)
    {
        for (int c = 0; c < worldHitPoint.Length; c++)
        {
            // Создаём луч из МИРОВОЙ позиции
            Ray ray = new Ray(worldHitPoint[c] + Vector3.up * 10f, Vector3.down);
            //Debug.DrawRay(worldHitPoint[c] + Vector3.up * 1000f, Vector3.down * 2000f, Color.red, 200f);
            //Debug.Log(worldHitPoint[c]);
            if (Physics.Raycast(ray, out RaycastHit hit, 10f, LayerMask.GetMask("Ground")))
            {
                MeshCollider meshCollider = GetComponent<MeshCollider>();
                if (meshCollider == null || meshCollider.sharedMesh == null)
                    return;

                int triIndex = hit.triangleIndex;

                int i = triIndex * 3;
                triangles[i] = -1;
                triangles[i + 1] = -1;
                triangles[i + 2] = -1;
            }
        }

        ApplyMeshChanges();
    }

    private void ApplyMeshChanges()
    {
        // Удаляем все треугольники с индексом -1
        triangles.RemoveAll(index => index == -1);
        mesh.triangles = triangles.ToArray();

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        // Обновим коллайдер
        GetComponent<MeshCollider>().sharedMesh = null;
        GetComponent<MeshCollider>().sharedMesh = mesh;
        //navMeshSurface.BuildNavMesh();
    }
}
