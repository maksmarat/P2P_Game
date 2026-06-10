using UnityEngine;

public class BulletMultiplier : MonoBehaviour
{
    private PlayerBullet power;
    public int[] level;
    // Start is called before the first frame update
    void Start()
    {
        power = gameObject.GetComponent<PlayerBullet>();
    }

    public void OnBulletMultiplierCollision(GameObject enemy)
    {
        float EnemyLenght = enemy.transform.localScale.y;

        if (enemy.transform.localScale.x > enemy.transform.localScale.z)
            EnemyLenght = enemy.transform.localScale.x;

        if (power != null)
            Shoot(enemy.transform.position, EnemyLenght, level[power.localBulletUpgradeLevel[power.collisionWithEnemyCount - 1]], power.collisionWithEnemyCount, power.collisionWithWallCount);
    }

    public void Shoot(Vector3 position, float EnemyLenght, int BulletMultiplierPower, int collisionWithEnemyCount, int collisionWithWallCount)
    {
        float angle = 360f / BulletMultiplierPower;

        for (int i = 0; i < BulletMultiplierPower; i++)
        {
            GameObject temp_bullet = Instantiate(gameObject, position, Quaternion.Euler(90, 90 + gameObject.transform.eulerAngles.y + i * angle, 0));

            temp_bullet.transform.position += temp_bullet.transform.up * EnemyLenght;
            temp_bullet.transform.position = new Vector3(temp_bullet.transform.position.x, transform.position.y, temp_bullet.transform.position.z);
            temp_bullet.GetComponent<PlayerBullet>().collisionWithEnemyCount = collisionWithEnemyCount;
            temp_bullet.GetComponent<PlayerBullet>().collisionWithWallCount = collisionWithWallCount;
            temp_bullet.GetComponent<PlayerBullet>().playerId = gameObject.GetComponent<PlayerBullet>().playerId;
        }

        Destroy(gameObject);
    }
}
