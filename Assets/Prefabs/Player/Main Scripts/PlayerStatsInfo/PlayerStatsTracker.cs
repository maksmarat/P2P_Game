using Unity.Netcode;
using UnityEngine;

public class PlayerStatsTracker : MonoBehaviour
{
    public PlayerStatsData stats = new PlayerStatsData();
    private Vector3 lastPosition;

    private PlayerMovement movement;

    void Start()
    {
        lastPosition = transform.position;
        movement = GetComponent<PlayerMovement>();
    }

    void Update()
    {
        float distance = Vector3.Distance(transform.position, lastPosition);
        if (distance < 15)
            stats.distanceTravelled += distance;
        lastPosition = transform.position;
    }

    public void AddDamageDealt(float amount)
    {
        stats.totalDamageDealt += amount;
    }

    public void AddEffectDamage(float amount)
    {
        stats.effectDamageDealt += amount;
    }

    public void AddDamageTaken(float amount)
    {
        stats.damageTaken += amount;
    }

    public void AddDamageAbsorbed(float amount)
    {
        stats.damageAbsorbed += amount;
    }

    public void AddHealingDone(float amount)
    {
        stats.healingDone += amount;
    }

    public void AddEnemyKill()
    {
        stats.enemiesKilled++;
    }
}

