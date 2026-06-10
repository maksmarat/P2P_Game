using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshCollider))]
public class ChunkedMeshGenerator : MonoBehaviour
{
    public int resolutionX = 10; // количество квадратов по ширине
    public int resolutionZ = 10; // по длине

    public void ReplaceAllFloorMeshes()
    {
        GameObject[] floors = GameObject.FindGameObjectsWithTag("floor");

        foreach (GameObject floor in floors)
        {
            ReplaceMeshOnFloor(floor);
        }
    }

    void ReplaceMeshOnFloor(GameObject floor)
    {
        MeshFilter mf = floor.GetComponent<MeshFilter>();
        MeshCollider mc = floor.GetComponent<MeshCollider>();

        if (mf == null || mc == null)
        {
            Debug.LogWarning($"'{floor.name}' отсутствует MeshFilter или MeshCollider.");
            return;
        }

        Bounds bounds = mf.sharedMesh.bounds;
        Vector3 size = bounds.size;
        Vector3 scale = floor.transform.localScale;

        float width = size.x * scale.x;
        float depth = size.z * scale.z;

        Mesh mesh = GenerateFlatMesh(width, depth, resolutionX, resolutionZ);
        mf.mesh = mesh;

        mc.sharedMesh = null;
        mc.sharedMesh = mesh;
    }

    Mesh GenerateFlatMesh(float width, float depth, int resX, int resZ)
    {
        Mesh mesh = new Mesh();

        int vertsX = resX + 1;
        int vertsZ = resZ + 1;
        Vector3[] vertices = new Vector3[vertsX * vertsZ];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[resX * resZ * 6];

        for (int z = 0; z < vertsZ; z++)
        {
            for (int x = 0; x < vertsX; x++)
            {
                int i = z * vertsX + x;
                float vx = (x / (float)resX) * width - width / 2f;
                float vz = (z / (float)resZ) * depth - depth / 2f;
                vertices[i] = new Vector3(vx, 0f, vz);
                uvs[i] = new Vector2(x / (float)resX, z / (float)resZ);
            }
        }

        int t = 0;
        for (int z = 0; z < resZ; z++)
        {
            for (int x = 0; x < resX; x++)
            {
                int i = z * vertsX + x;

                triangles[t++] = i;
                triangles[t++] = i + vertsX;
                triangles[t++] = i + 1;

                triangles[t++] = i + 1;
                triangles[t++] = i + vertsX;
                triangles[t++] = i + vertsX + 1;
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}