using UnityEngine;

public class EnemyMeleeAttack : MonoBehaviour, IEnemyAttack
{
    private GameObject sword;

    private void Awake()
    {
        sword = GetComponent<EnemyMovement>().sword;
    }

    public void Attack(Vector3 position, Vector3 rotation, float damage)
    {
        if (sword.TryGetComponent(out Animator anim))
        {
            anim.Play("Attack");
        }
    }
}
