using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PoisonZone : MonoBehaviour
{
    public float damage = 2f;
    public float tickInterval = 1f;
    public float duration = 5f; // время существования зоны
    public ulong playerId;

    private HashSet<EnemyMovement> enemiesInZone = new();

    void Start()
    {
        StartCoroutine(DamageLoop());
        Destroy(gameObject, duration); // автоматическое удаление
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out EnemyMovement enemy))
        {
            enemiesInZone.Add(enemy);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent(out EnemyMovement enemy))
        {
            enemiesInZone.Remove(enemy);
        }
    }

    IEnumerator DamageLoop()
    {
        while (true)
        {
            foreach (var enemy in enemiesInZone)
            {
                if (enemy != null)
                {
                    NetworkUtils.GetPlayerByNetworkId(playerId).GetComponent<PlayerStatsTracker>().stats.damage_from_Poison += damage;
                    enemy.TakeDamage(damage, 0, 0, 0, playerId, false);
                }
            }
            yield return new WaitForSeconds(tickInterval);
        }
    }
}
