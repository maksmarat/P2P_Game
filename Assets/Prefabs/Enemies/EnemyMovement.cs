using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using TMPro;
using UnityEngine.AI;

public class EnemyMovement : NetworkBehaviour
{
    [Header("Stats")]
    public float hp = 2f;
    public NetworkVariable<float> expForKill = new NetworkVariable<float>(
    0.1f,
    NetworkVariableReadPermission.Everyone,
    NetworkVariableWritePermission.Server
    );
    public NetworkVariable<float> damage = new NetworkVariable<float>(
    1f,
    NetworkVariableReadPermission.Everyone,
    NetworkVariableWritePermission.Server
    );
    public float chanceDropItem = 8;
    public float chanceDropItemMultiplier = 1;
    public float attackCd = 1f;
    public float damageDistance = 1f;
    public float shortestDistance = 100f;
    public float speed = 5f;

    [Header("Time")]
    public int DayEnemy = 0;
    public int NightEnemy = 0;

    [Header("Combat")]
    public GameObject bulletPrefab;
    public GameObject sword;
    public EnemyMeleeWeapon[] MeleeWeaponGameObjects;
    public List<Transform> weapons = new();
    public Transform weapon;
    public int activeWeaponIndex;
    public TextMeshPro text;

    [Header("AI")]
    public GameObject lightningPrefab;
    public GameObject damagePopupPrefab;
    private DamagePopup activePopup;
    private float lastDamageTime;
    private const float popupMergeTime = 0.2f;
    public float aiUpdateRate = 0.2f;

    private List<GameObject> players = new();
    private GameObject targetPlayer;
    private bool canAttack = true;

    private NavMeshAgent agent;
    private UniversalUpgradeSpawn upgradeSpawn;

    [Header("Visual Effects")]
    public GameObject poisonZonePrefab;

    public Material defaultMaterial;
    public Material fireMaterial;
    public Material iceMaterial;

    private Renderer enemyRenderer;
    private Coroutine burnCoroutine;
    private Coroutine slowCoroutine;
    private GameObject poisonZone;

    private bool isBurning = false;
    public bool isSlowed = false;

    private Vector3 startPos = new();

    [Header("Attack Types")]
    public EnemyAttackTypes enemyAttackType;
    private IEnemyAttack attackLogic;

    void Start()
    {
        enemyRenderer = GetComponentInChildren<MeshRenderer>();
        if (defaultMaterial == null && enemyRenderer != null)
        {
            defaultMaterial = enemyRenderer.material;
        }

        if (!IsHost) return;

        players.AddRange(GameObject.FindGameObjectsWithTag("Player"));
        upgradeSpawn = FindAnyObjectByType<UniversalUpgradeSpawn>();
        agent = GetComponent<NavMeshAgent>();

        WeaponSelectionRpc(activeWeaponIndex, hp, enemyAttackType);
        agent.enabled = true;
        startPos = transform.position;

        GetComponent<NavMeshAgent>().speed = speed;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        InvokeRepeating(nameof(UpdateAI), 0f, aiUpdateRate);
    }

    void OnClientDisconnected(ulong clientId)
    {
        players.Clear();
        players.AddRange(GameObject.FindGameObjectsWithTag("Player"));
    }

    private void Update()
    {
        RotateTowardsPlayer();
    }

    private void RotateTowardsPlayer()
    {
        if (targetPlayer == null) return;

        Vector3 direction = targetPlayer.transform.position - transform.position;
        direction.y = 0f; // убираем наклон по вертикали

        if (direction.sqrMagnitude > 0.001f) // чтобы избежать ошибки при очень маленьких значениях
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = lookRotation;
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

        if (canSeeTarget && dist < damageDistance + 1f && canAttack && agent.isActiveAndEnabled)
        {
            agent.isStopped = true;
            StartCoroutine(Attack());
        }
        else if (dist < shortestDistance && canAttack && agent.isActiveAndEnabled)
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
            if (dist < minDist && dist < shortestDistance && player.GetComponent<PlayerMovement>().currentHP.Value > 0.1f)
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

        Quaternion rotation = Quaternion.LookRotation(direction);

        AttackRpc(targetPosition, rotation.eulerAngles, damage.Value);

        yield return new WaitForSeconds(attackCd);
        canAttack = true;
    }

    [Rpc(SendTo.Everyone)]
    private void AttackRpc(Vector3 position, Vector3 rotation, float damage)
    {
        attackLogic?.Attack(position, rotation, damage);
    }

    void OnCollisionEnter(Collision collision)
    {
        switch (collision.gameObject.tag)
        {
            case "Bullet":
                PlayerBullet bullet = collision.gameObject.GetComponent<PlayerBullet>();
                TakeDamage(bullet.damage, bullet.criticalDamage, bullet.criticalChance, bullet.shieldVampirism, bullet.playerId, true);
                ApplyEffect(bullet.effectType, bullet.damage, bullet.playerId);
                bullet.OnCollisionWithEnemy(gameObject);
                break;
            case "Laser":
                LaserBeam laser = collision.gameObject.GetComponent<LaserBeam>();
                TakeDamage(laser.damage, laser.criticalDamage, laser.criticalChance, laser.shieldVampirism, laser.playerId, true);
                ApplyEffect(laser.effectType, laser.damage, laser.playerId);
                break;
            case "Paint Brush":
                PaintDamage paintBrush = collision.gameObject.GetComponent<PaintDamage>();
                TakeDamage(paintBrush.damage, paintBrush.criticalDamage, paintBrush.criticalChance, paintBrush.shieldVampirism, paintBrush.playerId, true);
                ApplyEffect(paintBrush.effectType, paintBrush.damage, paintBrush.playerId);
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

    void ApplyEffect(BulletEffectType type, float damage, ulong playerId)
    {
        switch (type)
        {
            case BulletEffectType.Fire:
                ApplyBurnEffect(1f, damage / 4, 5, playerId);
                break;
            case BulletEffectType.Poison:
                SpawnPoisonZone(damage, playerId);
                break;
            case BulletEffectType.Lightning:
                ChainLightning(damage / 3, playerId);
                break;
            case BulletEffectType.Ice:
                ApplyIceEffect(0.4f, 4f); // замедление на 40% на 4 секунды
                break;
        }
    }

    void ApplyBurnEffect(float interval, float damage, int ticks, ulong playerId)
    {
        // Убираем эффект льда (взаимоисключение)
        if (isSlowed)
        {
            StopCoroutine(slowCoroutine);
            ResetSlow();
        }

        if (isBurning)
        {
            StopCoroutine(burnCoroutine);
        }

        if (gameObject.activeSelf) { burnCoroutine = StartCoroutine(ApplyBurnDamage(interval, damage, ticks, playerId)); }
    }

    IEnumerator ApplyBurnDamage(float interval, float damage, int ticks, ulong playerId)
    {
        isBurning = true;

        if (enemyRenderer != null && fireMaterial != null)
            SetMaterial("Fire");

        for (int i = 0; i < ticks; i++)
        {
            yield return new WaitForSeconds(interval);
            NetworkUtils.GetPlayerByNetworkId(playerId).GetComponent<PlayerStatsTracker>().stats.damage_from_Fire += damage;
            TakeDamage(damage, 0, 0, 0, playerId, false);
        }

        ResetBurn();
    }

    void ResetBurn()
    {
        isBurning = false;
        if (enemyRenderer != null && defaultMaterial != null)
            SetMaterial("Default");
    }


    void SpawnPoisonZone(float damage, ulong playerId)
    {
        if (poisonZone != null) { return; }

        poisonZone = Instantiate(poisonZonePrefab, new Vector3(transform.position.x, -1.42f, transform.position.z), Quaternion.identity);
        if (damage == 0) poisonZone.GetComponent<PoisonZone>().enabled = false;
        else poisonZone.GetComponent<PoisonZone>().playerId = playerId;

        poisonZone.GetComponent<PoisonZone>().damage = damage / 10;
        poisonZone.transform.parent = transform;
        Destroy(gameObject, poisonZone.GetComponent<PoisonZone>().duration);
    }

    void ChainLightning(float damage, ulong playerId)
    {
        int chainCount = 4;
        float chainRadius = 4f;

        Collider[] hits = Physics.OverlapSphere(transform.position, chainRadius);
        int hit = 0;

        List<Vector3> chainPoints = new List<Vector3>(); // Для визуализации молнии
        chainPoints.Add(transform.position + Vector3.up * 0.2f); // Начало от текущего объекта

        foreach (var col in hits)
        {
            if (col.gameObject == this.gameObject) continue;
            if (col.TryGetComponent(out EnemyMovement otherEnemy))
            {
                float damageMultiplier = otherEnemy.isSlowed ? 1.5f : 1f;

                var player = NetworkUtils.GetPlayerByNetworkId(playerId);
                if (player != null)
                {
                    player.GetComponent<PlayerStatsTracker>().stats.damage_from_Lightning += damage * damageMultiplier;
                }

                otherEnemy.TakeDamage(damage * damageMultiplier, 0, 0, 0, playerId, false);

                chainPoints.Add(otherEnemy.transform.position + Vector3.up * 1.2f); // Добавим точку для линии

                hit++;
                damage /= 1.5f;
                if (hit >= chainCount) break;
            }
        }

        if (chainPoints.Count > 1)
        {
            GameObject go = Instantiate(lightningPrefab);
            go.GetComponent<LightningEffect>().DrawLightning(chainPoints);
        }
    }

    void ApplyIceEffect(float slowPercent, float duration)
    {
        // Убираем эффект огня (взаимоисключение)
        if (isBurning)
        {
            StopCoroutine(burnCoroutine);
            ResetBurn();
        }

        if (isSlowed)
        {
            StopCoroutine(slowCoroutine);
        }

        if (gameObject.activeSelf) { slowCoroutine = StartCoroutine(ApplySlow(slowPercent, duration)); }
    }

    IEnumerator ApplySlow(float slowPercent, float duration)
    {
        isSlowed = true;

        if (IsServer) { agent.speed *= (1f - slowPercent); }

        if (enemyRenderer != null && iceMaterial != null)
            SetMaterial("Ice");

        yield return new WaitForSeconds(duration);

        ResetSlow();
    }

    void ResetSlow()
    {
        isSlowed = false;

        if (IsServer) { agent.speed = speed; }

        if (enemyRenderer != null && defaultMaterial != null)
            SetMaterial("Default");
    }

    void SetMaterial(string materialType)
    {
        if (enemyRenderer == null) return;

        switch (materialType)
        {
            case "Fire":
                if (fireMaterial != null)
                    enemyRenderer.material = fireMaterial;
                break;
            case "Ice":
                if (iceMaterial != null)
                    enemyRenderer.material = iceMaterial;
                break;
            case "Default":
                if (defaultMaterial != null)
                    enemyRenderer.material = defaultMaterial;
                break;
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

    public void TakeDamage(float amount, float critMultiplier, float critChance, float shieldVampirism, ulong playerId, bool isBullet)
    {
        if (amount == 0 || hp <= 0) { return; }

        bool isCrit = Random.value < critChance;
        if (critMultiplier < 1) isCrit = false;

        float finalDamage = isCrit ? amount * critMultiplier : amount;

        hp -= finalDamage;
        
        var player = NetworkUtils.GetPlayerByNetworkId(playerId);
        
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
                float heal = amount * 10 * shieldVampirism;
                pm.armor = Mathf.Min(pm.armor + heal, pm.armorMax);
                player.GetComponent<PlayerStatsTracker>().AddHealingDone(heal);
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

            var player = NetworkUtils.GetPlayerByNetworkId(playerId);
            NetworkObject owner = null;

            if (player != null)
                owner = player.GetComponent<NetworkObject>();

            if (owner != null && owner.NetworkObjectId == playerId)
            {
                var pm = owner.GetComponent<PlayerMovement>();
                if (pm != null)
                {
                    pm.levelPrevious += expForKill.Value;
                    player.GetComponent<PlayerStatsTracker>().AddEnemyKill();
                }
            }

            if (!IsServer) { OnDestroyScalesClientRpc(true); }
            OnDestroyPublicRpc(true);
        }

        if (IsServer) UpdateAI();
    }

    [Rpc(SendTo.NotServer)]
    private void OnDestroyScalesClientRpc(bool isKilled)
    {
        if (isKilled)
            ApplyScalesWeight();
    }

    private void ApplyScalesWeight()
    {
        var localPlayerObj = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId);
        if (localPlayerObj != null)
        {
            var scalesController = localPlayerObj.GetComponent<ScalesController>();
            if (scalesController != null)
            {
                scalesController.AddWeightLeft(DayEnemy);
                scalesController.AddWeightRight(NightEnemy);
            }
        }
    }

    [Rpc(SendTo.Everyone)]
    public void OnDestroyPublicRpc(bool isKilled)
    {
        GetComponent<NavMeshAgent>().enabled = false;

        if (!IsServer)
        {
            gameObject.SetActive(false);
        }

        if (IsServer)
        {
            if (isKilled)
            {
                var localPlayerObj = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId);
                if (localPlayerObj != null)
                {
                    var scalesController = localPlayerObj.GetComponent<ScalesController>();
                    if (scalesController != null)
                    {
                        scalesController.AddWeightLeft(DayEnemy);
                        scalesController.AddWeightRight(NightEnemy);
                    }
                }

                if (Random.Range(1, (int)Mathf.Max(100 / (chanceDropItem * chanceDropItemMultiplier), 2)) == 2)
                {
                    upgradeSpawn.SpawnWeaponUpgradeRpc(transform.position, upgradeSpawn.GenerateWeaponUpgrade());
                }
            }

            gameObject.GetComponent<NetworkObject>().Despawn();
        }
    }

    [Rpc(SendTo.Everyone)]
    void WeaponSelectionRpc(int weaponIndex, float health, EnemyAttackTypes enemyAttackType)
    {
        weapons.AddRange(GetComponentsInChildren<Transform>());
        weapons = weapons.FindAll(w => w.gameObject.CompareTag("EnemyWeapon") && !w.gameObject.GetComponent<Collider>());

        hp = health;
        text.text = Mathf.Ceil(hp * 10).ToString();
        activeWeaponIndex = weaponIndex;

        switch (enemyAttackType)
        {
            case EnemyAttackTypes.EnemyRangedAttack:
                attackLogic = GetComponent<EnemyRangedAttack>();
                break;
            case EnemyAttackTypes.EnemyMeleeAttack:
                attackLogic = GetComponent<EnemyMeleeAttack>();
                break;
            case EnemyAttackTypes.EnemyAOERangedAttack:
                attackLogic = GetComponent<EnemyAOERangedAttack>();
                break;
        }

        for (int i = 0; i < weapons.Count; i++)
        {
            weapons[i].gameObject.SetActive(i == weaponIndex);
        }

        if (!IsServer) { return; }

        MeleeWeaponGameObjects = gameObject.transform.GetComponentsInChildren<EnemyMeleeWeapon>();

        foreach (EnemyMeleeWeapon temp_melee in MeleeWeaponGameObjects)
        {
            temp_melee.damage.Value = damage.Value / 2.5f;
        }
    }
}