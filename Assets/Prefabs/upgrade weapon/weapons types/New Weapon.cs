using UnityEngine;
using Unity.Netcode;

public class NewWeapon : NetworkBehaviour
{
    public int weaponInfo;
    public int weaponClass;
    public Material[] upgradeMaterial;
    public Sprite[] upgradeSprite;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            SetUpgradeRpc(weaponInfo, weaponClass);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void SetUpgradeRpc(int temp_weaponInfo, int temp_weaponClass)
    {
        weaponInfo = temp_weaponInfo;
        weaponClass = temp_weaponClass;
        gameObject.GetComponent<MeshRenderer>().material = upgradeMaterial[weaponClass * 3 + weaponInfo - 1];
    }

    public void PublicDestroy()
    {

        OnDestroyRpc();
    }

    [Rpc(SendTo.Everyone)]
    private void OnDestroyRpc()
    {
        gameObject.GetComponent<Collider>().enabled = false;
        gameObject.GetComponent<MeshRenderer>().enabled = false;

        if (IsServer)
            gameObject.GetComponent<NetworkObject>().Despawn();
    }
}
