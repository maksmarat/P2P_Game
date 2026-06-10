using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public class WallHp : MonoBehaviour
{
    public float hp = 4;
    public bool isDestroyable = false;
    // Start is called before the first frame update

    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Bullet"))
        {
            if (isDestroyable) { TakeDamage(1); }

            other.gameObject.GetComponent<PlayerBullet>().OnCollisionWithWall(other);
        }
    }

    void TakeDamage(float damage)
    {
        hp -= damage;

        if (hp <= 0)
        {
            Destroy(gameObject);
        }
    }
}
