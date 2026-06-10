using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using Unity.Netcode;
using TMPro;
using System.Collections.Generic;

public class BossController : NetworkBehaviour
{
    [Header("Базовые параметры")]
    public float maxHealth = 1000f;
    public float hp = 0;
    public float speed = 5f;
    public float addDamage = 0;

    [Header("Настройки сложности")]
    [Range(0, 6)]
    public int insertedArtifacts = 0;
    private float difficultyFactor = 0;

    [Header("Фазы")]
    private int currentPhase = 1;

    [Header("Навигация и цели")]
    private NavMeshAgent agent;
    private List<GameObject> players = new();
    private GameObject targetPlayer;
    private bool canAttack = true;

    [Header("Призывы")]
    public GameObject regularEnemyPrefab;
    public GameObject eliteEnemyPrefab;
    public Vector3[] spawnPoints;

    [Header("Атаки")]
    public GameObject projectilePrefab;
    public GameObject boomerangPrefab;
    public GameObject waveAttackPrefab;
    public Transform firePoint;

    [Header("AI")]
    public TextMeshPro text;
    public GameObject damagePopupPrefab;
    private DamagePopup activePopup;
    private float lastDamageTime;
    private float boomerangAttackCd;
    private const float popupMergeTime = 0.2f;
    public float aiUpdateRate = 0.2f;

    private Vector3 startPos = new();
    private EnemySpawn es;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) { return; }

        OffScalesRpc();
        agent = GetComponent<NavMeshAgent>();
        players.AddRange(GameObject.FindGameObjectsWithTag("Player"));

        // Уровень сложности: чем больше артефактов, тем слабее босс

        switch (insertedArtifacts)
        {
            case 0:
                difficultyFactor = 1.6f;
                break;
            case 1:
                difficultyFactor = 1.5f;
                break;
            case 2:
                difficultyFactor = 1.4f;
                break;
            case 3:
                difficultyFactor = 1.2f;
                break;
            case 4:
                difficultyFactor = 0.95f;
                break;
            case 5:
                difficultyFactor = 0.70f;
                break;
            case 6:
                difficultyFactor = 0.30f;
                break;
        }

        addDamage = difficultyFactor;

        maxHealth = maxHealth * (0.5f + 2f * difficultyFactor) * (0.5f + players.Count / 2f);
        hp = maxHealth;
        UpdateHealthClientRpc(hp, 0);

        agent.speed = 3f + 2f * difficultyFactor;

        es = FindAnyObjectByType<EnemySpawn>();

        StartCoroutine(SpawnEnemies());
        StartCoroutine(BossBehavior());
        StartCoroutine(BoomerangAttack());

        agent = GetComponent<NavMeshAgent>();

        agent.enabled = true;
        startPos = transform.position;

        GetComponent<NavMeshAgent>().speed = speed;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        InvokeRepeating(nameof(UpdateAI), 0f, aiUpdateRate);
    }

    [Rpc(SendTo.Everyone)]
    void OffScalesRpc()
    {
        var player = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId);
        if (player != null)
        {
            ScalesController sc = player.GetComponent<ScalesController>();
            sc.ResetWeights();
            Destroy(sc);
        }
    }

    void OnClientDisconnected(ulong clientId)
    {
        players.Clear();
        players.AddRange(GameObject.FindGameObjectsWithTag("Player"));
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;

        CheckPhase();
    }

    void CheckPhase()
    {
        float healthPercent = hp / maxHealth;

        if (healthPercent <= 0.75f && currentPhase == 1)
        {
            currentPhase = 2;
            boomerangAttackCd /= 2f;
            Debug.Log("Фаза 2 активирована!");
        }
        else if (healthPercent <= 0.35f && currentPhase == 2)
        {
            currentPhase = 3;
            boomerangAttackCd /= 2f;
            FindAnyObjectByType<TimeOfDayControl>().FullMoonTime();
            Debug.Log("Фаза 3 активирована!");
        }
    }

    IEnumerator BossBehavior()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.7f - difficultyFactor / 6f);

            switch (currentPhase)
            {
                case 1:
                    break;
                case 2:
                    CastWave();
                    break;
                case 3:
                    CastWave();
                    break;
            }
        }
    }

    IEnumerator BoomerangAttack()
    {
        boomerangAttackCd = boomerangPrefab.GetComponent<BoomerangBullet>().travelTime * 2;
        while (true)
        {
            yield return new WaitForSeconds(boomerangAttackCd);

            if (targetPlayer != null)
            {
                Vector3 spawnPosition = transform.position;
                Vector3 targetPosition = targetPlayer.transform.position;
                Vector3 direction = (targetPosition - spawnPosition).normalized;

                // Получаем поворот в сторону цели
                Quaternion rotation = Quaternion.LookRotation(direction);

                // Вызываем RPC, передавая позицию цели и нужный поворот
                SecondRangeAttackAnimationRpc(targetPosition, rotation.eulerAngles, addDamage);
            }
        }
    }

    void CastWave()
    {
        float fix_angle = Random.Range(0, 180f);
        // Вызываем RPC для всех клиентов
        CastWaveAnimationRpc(fix_angle, addDamage);
    }

    [Rpc(SendTo.Everyone)]
    private void CastWaveAnimationRpc(float fix_angle, float damage)
    {
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            // Вычисляем направление на основе угла
            Vector3 direction = Quaternion.Euler(0, fix_angle + angle, 0) * Vector3.forward;
            Vector3 rotation = Quaternion.LookRotation(direction).eulerAngles;

            GameObject bullet = Instantiate(waveAttackPrefab, firePoint.position, Quaternion.Euler(rotation));

            bullet.transform.eulerAngles += new Vector3(90, 0, 0);

            bullet.transform.position = new Vector3(firePoint.position.x, firePoint.position.y + 0.197137f, firePoint.position.z);

            bullet.GetComponent<EnemyBullet>().damage += damage;
        }
    }


    IEnumerator SpawnEnemies()
    {
        while (true)
        {
            if (es.playerSpawnCooldown > 1.8f)
            {
                es.playerSpawnCooldown /= 1.3f;
            }
            else
            {
                es.enemyAddHp += Random.Range(2, 8);
                es.enemyDamage = (es.enemyDamage + 0.3f) * 1.05f;
            }


            yield return new WaitForSeconds(20f);
        }
    }

    void UpdateAI()
    {
        CleanupPlayers();
        FindNearestPlayer();

        if (targetPlayer == null)
        {
            if (agent.isActiveAndEnabled)
            {
                agent.isStopped = false;
                agent.SetDestination(startPos);
            }
            return;
        }

        float dist = Vector3.Distance(transform.position, targetPlayer.transform.position);

        bool canSeeTarget = HasLineOfSight(transform.position + Vector3.up * 1f, targetPlayer.transform.position + Vector3.up * 1f); // немного приподнимаем для точности

        if (canSeeTarget && dist < 20f && canAttack && agent.isActiveAndEnabled)
        {
            agent.isStopped = true;
            StartCoroutine(Attack());
        }
        else if (dist < 80 && canAttack && agent.isActiveAndEnabled)
        {
            agent.isStopped = false;
            agent.SetDestination(targetPlayer.transform.position);
        }

    }

    // Проверяем, есть ли прямая видимость (без стены) до игрока
    bool HasLineOfSight(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        float distance = direction.magnitude;
        return !Physics.Raycast(from, direction.normalized, distance, LayerMask.GetMask("Wall"));
    }


    void CleanupPlayers()
    {
        players.RemoveAll(p => p == null);
    }

    void FindNearestPlayer()
    {
        float minDist = float.MaxValue;
        targetPlayer = null;

        foreach (var player in players)
        {
            float dist = Vector3.Distance(transform.position, player.transform.position);
            if (dist < minDist && dist < 120 && player.GetComponent<PlayerMovement>().currentHP.Value > 0.1f)
            {
                minDist = dist;
                targetPlayer = player;
            }
        }
    }

    IEnumerator Attack()
    {
        canAttack = false;

        Vector3 spawnPosition = transform.position;
        Vector3 targetPosition = targetPlayer.transform.position;
        Vector3 direction = (targetPosition - spawnPosition).normalized;

        // Получаем поворот в сторону цели
        Quaternion rotation = Quaternion.LookRotation(direction);

        // Вызываем RPC, передавая позицию цели и нужный поворот
        FirstRangeAttackAnimationRpc(targetPosition, rotation.eulerAngles, addDamage);

        yield return new WaitForSeconds(0.8f - difficultyFactor / 4f);
        canAttack = true;
    }

    [Rpc(SendTo.Everyone)]
    private void FirstRangeAttackAnimationRpc(Vector3 position, Vector3 rotation, float damage)
    {
        GameObject bullet = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
        bullet.transform.eulerAngles = rotation;
        bullet.transform.position = new Vector3(transform.position.x, position.y + 0.197137f, transform.position.z);
        bullet.transform.eulerAngles += new Vector3(90, 0, 0);

        bullet.GetComponent<EnemyBullet>().damage += damage;
    }

    [Rpc(SendTo.Everyone)]
    private void SecondRangeAttackAnimationRpc(Vector3 position, Vector3 rotation, float damage)
    {
        GameObject bullet = Instantiate(boomerangPrefab, firePoint.position, Quaternion.identity);
        bullet.GetComponent<EnemyBullet>().damage += damage;

        var boomerang = bullet.GetComponent<BoomerangBullet>();
        if (boomerang != null)
        {
            boomerang.Initialize(position); // берём позицию игрока один раз
        }
    }



    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("MeleeTypeWeapon") && other.transform.parent.GetComponent<PlayerMeleeWeapon>().animator.GetCurrentAnimatorStateInfo(0).IsName("Attack Animation"))
        {
            var MeleeWeapon = other.transform.parent.gameObject.GetComponent<PlayerMeleeWeapon>();
            TakeDamage(MeleeWeapon.damage, MeleeWeapon.criticalDamage, MeleeWeapon.criticalChance, MeleeWeapon.shieldVampirism, MeleeWeapon.playerId, true);
            MeleeWeapon.PlayOnCollisionWithEnemyAnimation();
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        switch (collision.gameObject.tag)
        {
            case "Bullet":
                PlayerBullet bullet = collision.gameObject.GetComponent<PlayerBullet>();
                TakeDamage(bullet.damage, bullet.criticalDamage, bullet.criticalChance, bullet.shieldVampirism, bullet.playerId, true);
                bullet.OnCollisionWithEnemy(gameObject);
                break;
            case "Laser":
                LaserBeam laser = collision.gameObject.GetComponent<LaserBeam>();
                TakeDamage(laser.damage, laser.criticalDamage, laser.criticalChance, laser.shieldVampirism, laser.playerId, true);
                break;
            case "Paint Brush":
                PaintDamage paintBrush = collision.gameObject.GetComponent<PaintDamage>();
                TakeDamage(paintBrush.damage, paintBrush.criticalDamage, paintBrush.criticalChance, paintBrush.shieldVampirism, paintBrush.playerId, true);
                break;
            case "KillAura":
                TakeDamage(1f, 0, 0, 0, 99999, false);
                break;
            case "ExplosionAura":
                var explosion = collision.gameObject.GetComponent<ExplosionBullet>();
                NetworkUtils.GetPlayerByNetworkId(explosion.playerId).GetComponent<PlayerStatsTracker>().stats.damage_from_ExplosionAura += explosion.damage;
                TakeDamage(explosion.damage, 0, 0, 0, explosion.playerId, false);
                break;
        }
    }

    public void TakeDamage(float amount, float critMultiplier, float critChance, float shieldVampirism, ulong playerId, bool isBullet)
    {
        if (amount == 0 || hp <= 0) { return; }

        bool isCrit = Random.value < critChance;
        if (critMultiplier < 1) isCrit = false;

        float finalDamage = isCrit ? amount * critMultiplier : amount;

        hp -= finalDamage;

        var player = NetworkUtils.GetPlayerByNetworkId(playerId);

        player.GetComponent<PlayerStatsTracker>().stats.damage_to_EnemyBoss += finalDamage;

        if (player != null)
        {
            if (isBullet)
                player.GetComponent<PlayerStatsTracker>().AddDamageDealt(finalDamage);
            else
                player.GetComponent<PlayerStatsTracker>().AddEffectDamage(finalDamage);
        }

        if (shieldVampirism > 0)
        {
            var pm = player.GetComponent<PlayerMovement>();

            if (pm != null && pm.armor < pm.armorMax)
            {
                pm.armor += amount * 10 * shieldVampirism;
            }
        }

        ShowDamagePopup(finalDamage, isCrit, isBullet);
        UpdateHealthClientRpc(hp, playerId);
    }

    private void ShowDamagePopup(float damage, bool isCrit, bool isBullet)
    {
        /*float now = Time.time;

        if (activePopup != null && now - lastDamageTime <= popupMergeTime)
        {
            activePopup.AddDamage(damage);
            activePopup.transform.position = transform.position + Vector3.up * 0.6f;
        }
        else*/

        GameObject go = Instantiate(damagePopupPrefab, transform.position + Vector3.up * 0.6f + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)), Quaternion.identity);

        if (isCrit)
        {
            go.transform.GetChild(0).GetComponent<TextMeshPro>().color = Color.red;
            go.transform.GetChild(0).GetComponent<TextMeshPro>().fontSize *= 1.5f;
        }

        if (!isBullet)
        {
            var color = go.transform.GetChild(0).GetComponent<TextMeshPro>();
            color.color = new Color(color.color.r, color.color.g, color.color.b, 0.6f);
            color.fontSize /= 1.5f;
        }

        activePopup = go.GetComponent<DamagePopup>();
        activePopup.Setup(damage);


        //lastDamageTime = now;
    }

    [Rpc(SendTo.Everyone)]
    void UpdateHealthClientRpc(float newHp, ulong playerId)
    {
        hp = newHp;
        text.text = Mathf.Ceil(hp * 10).ToString();

        if (hp <= 0)
        {
            hp = 0;
            text.text = Mathf.Ceil(hp * 10).ToString();

            OnDestroyPublicRpc();
        }
    }

    [Rpc(SendTo.Everyone)]
    public void OnDestroyPublicRpc()
    {
        GetComponent<NavMeshAgent>().enabled = false;

        if (!IsServer)
        {
            gameObject.SetActive(false);
        }

        if (IsServer) 
        { 
            FindAnyObjectByType<PlayerDeath>().ShowFinalStatsRpc(true);
            gameObject.GetComponent<NetworkObject>().Despawn();
        }
    }
}
