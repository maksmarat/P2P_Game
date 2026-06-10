using UnityEngine;
using Unity.Netcode;

public class DisposableUpgrade : NetworkBehaviour
{
    public int disposableUpgradeInfo;
    public Material[] upgradeMaterial;
    public Sprite[] upgradeSprite;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            SetUpgradeRpc(disposableUpgradeInfo);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void SetUpgradeRpc(int temp_weaponInfo)
    {
        disposableUpgradeInfo = temp_weaponInfo;
        gameObject.GetComponent<MeshRenderer>().material = upgradeMaterial[disposableUpgradeInfo - 1];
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