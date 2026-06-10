using System.Collections;
using UnityEngine;

public class EnemyRangedAttack : MonoBehaviour, IEnemyAttack
{
    public GameObject bulletPrefab;
    public float bulletSpeed = 10f;
    public const float base_damage = 1f;

    private Transform weapon;

    private void Awake()
    {
        weapon = GetComponent<EnemyMovement>().weapon;
    }

    public void Attack(Vector3 position, Vector3 rotation, float damage)
    {
        GameObject bullet = Instantiate(bulletPrefab, weapon.position, Quaternion.identity);
        EnemyBullet eb = bullet.GetComponent<EnemyBullet>();

        eb.damage = base_damage * damage;
        eb.speed = bulletSpeed;

        bullet.transform.eulerAngles = rotation;
        bullet.transform.position = new Vector3(bullet.transform.position.x, position.y + 0.197137f, bullet.transform.position.z);
        bullet.transform.eulerAngles += new Vector3(90, 0, 0);
    }
}
