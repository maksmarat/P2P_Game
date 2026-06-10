using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.AI;
using Unity.AI.Navigation;

public enum EnemyAttackTypes
{
    EnemyRangedAttack,
    EnemyMeleeAttack,
    EnemyAOERangedAttack
}

public interface IEnemyAttack
{
    void Attack(Vector3 position, Vector3 rotation, float damage);
}

public class EnemySpawn : NetworkBehaviour
{
    public GameObject[] enemyDayGameObjects;
    public GameObject[] enemyNightGameObjects;
    public GameObject[] enemyFullMoonGameObjects;
    public GameObject portalPrefab;

    private float enemyDayHp = 1;
    private float enemyNightHp = 1;
    private float enemyFullMoonHp = 5;
    
    public float enemyDamage = 0;
    private float enemyDamageMultiplier = 1;
    public float enemyAddHp = 0;
    private float dayTimeAddHp = 6;
    private float dayTimeAddDamage = 0.3f;
    private float chanceDropItemMultiplier = 1;
    private float expMultiplier = 1;

    private int regionId = 0;
    private bool isStart = true;

    public int dayTime = 0;
    public float StartDelay = 0;
    public float portalActiveTime = 60f;
    public float portalSpawnCooldown = 3f;
    public float playerSpawnRadius = 30f;
    public float playerSpawnCooldown = 3f;

    private GameObject currentPortal;

    private List<List<Vector2Int>> groundPoints = new();
    private NavMeshSurface surface;

    private void Start()
    {
        dayTimeAddHp *= DifficultyManager.Instance.GetEnemyHealthMultiplier();
        enemyDayHp *= DifficultyManager.Instance.GetEnemyHealthMultiplier();
        enemyNightHp *= DifficultyManager.Instance.GetEnemyHealthMultiplier();
        enemyFullMoonHp *= DifficultyManager.Instance.GetEnemyHealthMultiplier();

        chanceDropItemMultiplier *= DifficultyManager.Instance.GetLootDropMultiplier();
        expMultiplier *= DifficultyManager.Instance.GetEnemyExpMultiplier();
        enemyDamageMultiplier = DifficultyManager.Instance.GetEnemyDamageMultiplier();
        dayTimeAddDamage *= DifficultyManager.Instance.GetEnemyDamageMultiplier();
    }

    public void WaitForSpawn(List<List<Vector2Int>> temp_GroundPoints)
    {
        if (!IsServer) return;
        surface = GetComponent<NavMeshSurface>();
        FitNavMeshToFloors(surface);

        groundPoints = temp_GroundPoints;
    }

    void FitNavMeshToFloors(NavMeshSurface surface)
    {
        var floors = GameObject.FindGameObjectsWithTag("floor");

        if (floors.Length == 0) return;

        Bounds bounds = new Bounds(floors[0].transform.position, Vector3.zero);
        foreach (var f in floors)
            bounds.Encapsulate(f.GetComponent<Collider>().bounds);

        surface.center = bounds.center;
        surface.size = bounds.size;

        surface.BuildNavMesh();
    }

    public void WaitForStart()
    {
        StartCoroutine(PortalSpawnRoutine());
        StartCoroutine(SpawnNearPlayersRoutine());
    }

    public void SwitchDayTime()
    {
        if (isStart)
        {
            isStart = false;
            return;
        }

        foreach(var enemies in FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None))
        {
            enemies.OnDestroyPublicRpc(false);
        }

        if (currentPortal)
        {
            currentPortal.GetComponent<NetworkObject>().Despawn();
            Destroy(currentPortal);
        }

        switch (dayTime)
        {
            case 0:
                enemyDayHp = (enemyDayHp + dayTimeAddHp) * (1 + (dayTimeAddHp / 30));
                break;
            case 1:
                enemyNightHp = (enemyNightHp + dayTimeAddHp) * (1 + (dayTimeAddHp / 30));
                break;
            case 2:
                enemyFullMoonHp = (enemyFullMoonHp + dayTimeAddHp * 2.5f) * (1 + (dayTimeAddHp / 10));
                break;
        }

        enemyDamage = (enemyDamage + dayTimeAddDamage) * 1 + (dayTimeAddDamage / 8);
    }

    // Появление портала и спавн врагов из него
    private IEnumerator PortalSpawnRoutine()
    {
        while (true)
        {
            // Найдём валидную точку на карте
            Vector3 spawnPoint = FindValidPoint();

            if (spawnPoint != Vector3.zero)
            {
                currentPortal = Instantiate(portalPrefab, spawnPoint, Quaternion.identity);
                currentPortal.GetComponent<NetworkObject>().Spawn();

                float timer = 0f;
                while (timer < portalActiveTime)
                {
                    SpawnEnemyAtPositionServerRpc(spawnPoint);
                    yield return new WaitForSeconds(portalSpawnCooldown);
                    timer += portalSpawnCooldown;
                }

                // Удалим портал
                if (currentPortal)
                {
                    currentPortal.GetComponent<NetworkObject>().Despawn();
                    Destroy(currentPortal);
                }
            }
            else { yield return new WaitForSeconds(portalSpawnCooldown); }
        }
    }

    // Спавн врагов рядом с каждым игроком
    private IEnumerator SpawnNearPlayersRoutine()
    {
        while (true)
        {
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                GameObject player = client.PlayerObject.gameObject;
                int roll = Random.Range(0, 100);

                int count = roll switch
                {
                    < 65 => 1,
                    < 85 => 2,
                    < 95 => 3,
                    _ => 4
                };

                for (int i = 0; i < count; i++)
                {
                    Vector3 spawnPoint = FindValidPointNear(player.transform.position, playerSpawnRadius);
                    if (spawnPoint != Vector3.zero) { SpawnEnemyAtPositionServerRpc(spawnPoint); }
                }
            }

            yield return new WaitForSeconds(playerSpawnCooldown);
        }
    }

    // Спавн врага по координате
    [ServerRpc]
    public void SpawnEnemyAtPositionServerRpc(Vector3 position)
    {
        GameObject instance = null;
        int rand = 0;
        float hp = 0;
        float add_hp = Random.Range(0, 2f);
        enemyDamage += Random.Range(0, dayTimeAddDamage / 100f);
        enemyAddHp += Random.Range(0, dayTimeAddHp / 200f);
        switch (dayTime)
        {
            case 0:
                hp = enemyDayHp + add_hp;
                rand = Random.Range(0, enemyDayGameObjects.Length);
                instance = Instantiate(enemyDayGameObjects[rand], position, Quaternion.identity);
                break;
            case 1:
                hp = enemyNightHp + add_hp;
                rand = Random.Range(0, enemyNightGameObjects.Length);
                instance = Instantiate(enemyNightGameObjects[rand], position, Quaternion.identity);
                break;
            case 2:
                hp = enemyFullMoonHp + add_hp;
                rand = Random.Range(0, enemyFullMoonGameObjects.Length);
                instance = Instantiate(enemyFullMoonGameObjects[rand], position, Quaternion.identity);
                break;
            default:
                rand = Random.Range(0, enemyDayGameObjects.Length);
                instance = Instantiate(enemyDayGameObjects[rand], position, Quaternion.identity);
                break;
        }
        
        var enemy = instance.GetComponent<EnemyMovement>();
        enemy.hp += hp + enemyAddHp;
        enemy.chanceDropItemMultiplier = chanceDropItemMultiplier;

        if (enemy.sword != null)
        {
            enemy.activeWeaponIndex = Random.Range(0, 2);

            if (enemy.activeWeaponIndex == 1)
            {
                enemy.enemyAttackType = EnemyAttackTypes.EnemyRangedAttack;
                enemy.damageDistance = 9f;
            }
        }

        instance.GetComponent<NavMeshAgent>().stoppingDistance = enemy.damageDistance;
        instance.GetComponent<NetworkObject>().Spawn();

        enemy.damage.Value = enemy.damage.Value * enemyDamageMultiplier + enemyDamage;
        enemy.expForKill.Value *= expMultiplier;
    }

    // Найти точку на навмеш-сетке
    private Vector3 FindValidPoint()
    {
        LayerMask checkMask = LayerMask.GetMask("Wall", "Start");
        Vector3 halfExtents = new Vector3(2f, 0.8f, 2f);

        if (regionId == -1) { return Vector3.zero; }

        for (int i = 0; i < 200; i++) // пробуем 20 раз
        {
            Vector2Int pos = groundPoints[regionId][Random.Range(0, groundPoints[regionId].Count)];
            Vector3 randomPoint = new Vector3(pos.x + Random.Range(-1f, 1f), -0.5f, pos.y + Random.Range(-1f, 1f));

            if (Physics.OverlapBox(randomPoint, halfExtents, Quaternion.identity, checkMask).Length == 0)
            {
                return randomPoint;
            }
        }

        // если ничего не найдено — fallback в центр карты
        return Vector3.zero;
    }

    private Vector3 FindValidPointNear(Vector3 center, float minRadius = 20f, float maxRadius = 30f)
    {
        LayerMask checkMask = LayerMask.GetMask("Wall", "Start");
        Vector3 halfExtents = new Vector3(1f, 0.05f, 1f);
        
        regionId = GetRegionByPosition(center);
        if (regionId == -1) { return Vector3.zero; }

        for (int i = 0; i < 200; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle.normalized * Random.Range(minRadius, maxRadius);
            Vector3 randomOffset = new Vector3(randomCircle.x, 0f, randomCircle.y);
            Vector3 randomPoint = center + randomOffset;

            if (groundPoints[regionId].Contains(new Vector2Int((int)randomPoint.x, (int)randomPoint.z)))
            {
                if (Physics.OverlapBox(randomPoint, halfExtents, Quaternion.identity, checkMask).Length == 0)
                {
                    return new Vector3(randomPoint.x, -0.5f, randomPoint.z);
                }
            }
        }

        return Vector3.zero;
    }

    public int GetRegionByPosition(Vector3 position)
    {
        Vector2Int pos2D = new Vector2Int(Mathf.RoundToInt(position.x), Mathf.RoundToInt(position.z));

        for (int i = 0; i < groundPoints.Count; i++)
        {
            if (groundPoints[i].Contains(pos2D))
                return i;
        }

        return -1; // вне всех регионов
    }
}
