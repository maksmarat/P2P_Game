using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class EnemyBullet : MonoBehaviour
{
    public float speed = 20;
    public float damage = 1;
    public bool isWeak = true;

    private GameObject player;

    private float lookY = 0;
    void Awake()
    {
        player = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId);
        Destroy(gameObject, 4f);

        lookY = transform.position.y;

        //transform.eulerAngles = new Vector3(90, transform.eulerAngles.y, transform.eulerAngles.z);
    }

    void Update()
    {
        transform.position += transform.up * speed * Time.deltaTime;

        if (transform.position.y != lookY)
            transform.position = new Vector3(transform.position.x, lookY, transform.position.z);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            TakeDamage(other.GetComponent<NetworkObject>().NetworkObjectId, damage);

            Destroy(gameObject);
        }

        if (other.gameObject.CompareTag("Wall") || (other.gameObject.CompareTag("MeleeTypeWeapon") || other.gameObject.CompareTag("Bullet")) && isWeak)
        {
            Destroy(gameObject);
        }
    }

    private void TakeDamage(ulong id, float damage)
    {
        if (id != player.GetComponent<NetworkObject>().NetworkObjectId) { return; }

        PlayerMovement pm = player.GetComponent<PlayerMovement>();

        player.GetComponent<PlayerStatsTracker>().AddDamageTaken(damage);
        pm.armor -= damage;

        if (pm.armor < 0)
        {
            pm.hp += pm.armor;
            pm.armor = 0;
        }
    }

}
