using Unity.Netcode;

public class EnemyMeleeWeapon : NetworkBehaviour
{
    public NetworkVariable<float> damage = new NetworkVariable<float>(
    0,
    NetworkVariableReadPermission.Everyone,
    NetworkVariableWritePermission.Server
    );

    public float criticalChance = 0f;
    public float criticalDamage = 1.8f;
    public float shieldVampirism = 1f;
}
