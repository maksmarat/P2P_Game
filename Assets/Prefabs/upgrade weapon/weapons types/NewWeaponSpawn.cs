using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class NewWeaponSpawn : NetworkBehaviour
{
    public GameObject newWeaponObject;
    public int count = 1000;

    private List<Vector2Int> validPoint = new();

    // Update is called once per frame
    void Update()
    {

    }

    [Rpc(SendTo.Server)]
    public void SpawnUpgradeObjectRpc(Vector3 position, int weaponInfo, int weaponClass)
    {
        position.y = -1.42f;

        Vector3 halfExtents = new Vector3(1f, 0.05f, 2f); // Габариты проверки
        float searchRadius = 40f; // Радиус в который ищем свободное место
        float step = 0.5f; // Шаг поиска

        Vector3? validPosition = FindFreePosition(position, halfExtents, searchRadius, step);

        if (validPosition != null)
        {
            GameObject temp_bullet = Instantiate(newWeaponObject, validPosition.Value, Quaternion.identity);
            temp_bullet.transform.Rotate(0, -90, 0);
            temp_bullet.GetComponent<NewWeapon>().weaponInfo = weaponInfo;
            temp_bullet.GetComponent<NewWeapon>().weaponClass = weaponClass;

            NetworkObject netObj = temp_bullet.GetComponent<NetworkObject>();
            netObj.Spawn();
        }
    }

    private Vector3? FindFreePosition(Vector3 center, Vector3 halfExtents, float maxRadius, float step)
    {
        LayerMask checkMask = LayerMask.GetMask("Wall", "Upgrade Weapon", "Disposable Upgrade", "New Weapon", "Start");

        for (float radius = 0; radius <= maxRadius; radius += step)
        {
            for (float x = -radius; x <= radius; x += step)
            {
                for (float z = -radius; z <= radius; z += step)
                {
                    Vector3 testPos = new Vector3(center.x + x, center.y, center.z + z);
                    if (Physics.OverlapBox(testPos, halfExtents, Quaternion.identity, checkMask).Length == 0)
                    {
                        return testPos;
                    }
                }
            }
        }

        return null; // Не нашли свободное место
    }



    public void WaitForSpawn(List<List<Vector2Int>> GroundPoints)
    {
        for (int i = 0; i < GroundPoints.Count; i++)
        {
            validPoint.AddRange(GroundPoints[i]);
        }

        PlayerMovement[] pm = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);

        for (int i = 0; i < pm.Length; i++)
        {
            for (int c = 0; c < count; c++)
            {
                Vector3 position;
                bool valid = false;

                for (int attempts = 0; attempts < 40 && !valid; attempts++)
                {
                    Vector2Int pos = validPoint[Random.Range(0, validPoint.Count)];

                    position = new Vector3(pos.x + Random.Range(-1f, 1f), -1.42f, pos.y + Random.Range(-1f, 1f));

                    Vector3 halfExtents = new Vector3(1f, 0.05f, 2f);

                    // Проверка, есть ли коллайдеры в этом месте
                    if (!Physics.CheckBox(position, halfExtents))
                    {
                        //if (Mathf.Abs(position.x) > 30f && Mathf.Abs(position.z) > 30f)
                        {
                            valid = true;

                            // Создание куба
                            SpawnUpgradeObjectRpc(position, c % 3 + 1, pm[i].classNumber);
                        }
                    }
                }
            }
        }
    }
}
