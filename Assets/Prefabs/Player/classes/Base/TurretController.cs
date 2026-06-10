using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class TurretController : NetworkBehaviour
{
    [Header("Components")]
    public Transform turretHead;
    public Transform firePoint;
    public GameObject bulletPrefab;
    public Transform blades;

    [Header("Settings")]
    public float lifeTime = 20f;
    public float rotationSpeed = 5f;
    public float fireRate = 1f;
    public float bulletDamage = 1f;
    public LayerMask wallLayer;

    public ulong playerId;
    private ulong localId;
    // время до следующего выстрела
    private float fireCooldown = 0.5f;
    // Текущая цель (первый вошедший враг)
    public Transform targetEnemy = null;

    // Опционально можно хранить список врагов в зоне триггера,
    // если нужно выбирать ближайшего, но для простоты берем первого
    private void Start()
    {
        localId = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId).GetComponent<NetworkObject>().NetworkObjectId;

        if (!IsServer) { return; }

        StartCoroutine(PublicDestroy());
        GetComponent<SphereCollider>().enabled = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Enemy") && targetEnemy == null)
        {
            targetEnemy = other.transform;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Enemy") && other.transform == targetEnemy)
        {
            targetEnemy = null;
        }
    }

    private void FixedUpdate()
    {
        if (targetEnemy == null)
        {
            GetComponent<SphereCollider>().enabled = false;
            GetComponent<SphereCollider>().enabled = true;
        }
    }

    private void Update()
    {
        blades.Rotate(0, Time.deltaTime * 500, 0);
        // Если в зоне есть цель
        if (IsServer && targetEnemy != null)
        {
            // Направление от точки выстрела к врагу
            Vector3 direction = targetEnemy.position - firePoint.position;
            // Если турель вращается только по горизонтали, обнуляем компонент Y
            direction.y = 0f;

            // Проверяем, что между турелью и врагом нет стены
            Ray ray = new Ray(firePoint.position, direction.normalized);
            float distance = direction.magnitude;
            if (!Physics.Raycast(ray, distance, wallLayer))
            {
                // Поворачиваем turretHead к цели с плавностью
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                turretHead.rotation = Quaternion.Slerp(turretHead.rotation, targetRotation, Time.deltaTime * rotationSpeed);

                // Стреляем раз в секунду (с fireRate выстрелов в секунду)
                fireCooldown -= Time.deltaTime;
                if (fireCooldown <= 0f)
                {
                    FireBulletRpc(playerId);
                    fireCooldown = 1f / fireRate;
                }
            }
        }
    }

    [Rpc(SendTo.Everyone)]
    public void FireBulletRpc(ulong id)
    {
        if (bulletPrefab != null && firePoint != null)
        {
            var instance = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
            instance.GetComponent<PlayerBullet>().damage = 0;
            if (localId == id)
            {
                instance.GetComponent<PlayerBullet>().damage = bulletDamage;
                instance.GetComponent<PlayerBullet>().playerId = id;
            }
            
        }
        else
        {
            Debug.LogWarning("Не задан префаб пули или firePoint");
        }
    }

    IEnumerator PublicDestroy()
    {
        yield return new WaitForSeconds(lifeTime);
        gameObject.GetComponent<NetworkObject>().Despawn();
    }
}
