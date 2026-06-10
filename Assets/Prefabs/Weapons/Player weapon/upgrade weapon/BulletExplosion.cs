using UnityEngine;

public class BulletExplosion : MonoBehaviour
{
    public GameObject ExplosionSphere;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnBulletExplosionCollision(int level)
    {
        Explosion(level + 1);
    }

    public void Explosion(int level)
    {
        ExplosionSphere.GetComponent<ExplosionBullet>().damage = 0.4f * level;
        ExplosionSphere.GetComponent<ExplosionBullet>().radius = 4 * level;
        GameObject temp_explosion = Instantiate(ExplosionSphere, transform.position, Quaternion.identity);

        temp_explosion.GetComponent<ExplosionBullet>().playerId = gameObject.GetComponent<PlayerBullet>().playerId;
    }
}
