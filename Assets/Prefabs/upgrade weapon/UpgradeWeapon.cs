using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class UpgradeWeapon : NetworkBehaviour
{
    public int upgradeInfo;
    public int upgradeLevel;

    [SerializeField]
    public List<UpgradeWeaponDefinition> upgradeWeaponDefinitions;

    private void SetVisuals(int infoId, int level)
    {
        var def = upgradeWeaponDefinitions.Find(u => u.upgradeId == infoId);
        if (def == null || level < 0 || level >= def.levels.Count)
        {
            level = 0;
        }

        var lvlData = def.levels[level];
        GetComponent<MeshRenderer>().material = lvlData.material;
        // доступ к lvlData.sprite Ч например, в инвентаре
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (IsServer)
        {
            SetUpgradeRpc(upgradeInfo, upgradeLevel);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void SetUpgradeRpc(int temp_upgradeInfo, int temp_upgradeLevel)
    {
        upgradeInfo = temp_upgradeInfo;
        upgradeLevel = temp_upgradeLevel;
        SetVisuals(upgradeInfo, upgradeLevel);
    }

    public void PublicDestroy()
    {
        OnDestroyRpc();
    }

    [Rpc(SendTo.Everyone)]
    private void OnDestroyRpc()
    {
        GetComponent<Collider>().enabled = false;
        GetComponent<MeshRenderer>().enabled = false;

        if (IsServer)
            GetComponent<NetworkObject>().Despawn();
    }
}
