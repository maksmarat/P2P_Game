using Unity.Netcode;
using UnityEngine;

public class PlayerMeleeWeapon : NetworkBehaviour
{
    public float damage = 1f;
    public float criticalChance = 0f;
    public float criticalDamage = 1.8f;
    public float shieldVampirism = 1f;
    public ulong playerId;

    public GameObject Player;
    public Animator animator;

    void Start()
    {
        if (!IsLocalPlayer) { return; }

        playerId = Player.GetComponent<NetworkObject>().NetworkObjectId;
    }

    public void PlayAttackAnimation(float animSpeed)
    {
        if (animator != null)
        {
            animator.SetFloat("speed", animSpeed);
            animator.ResetTrigger("Attack"); // гарантируем сброс
            animator.SetTrigger("Attack");
        }
    }

    public void PlayOnCollisionWithEnemyAnimation()
    {
    }
}
