using Unity.Netcode;
using UnityEngine;

public class TransitionPortal : NetworkBehaviour
{
    public NetworkVariable<int> regionId = new NetworkVariable<int>(
    -1,
    NetworkVariableReadPermission.Everyone,
    NetworkVariableWritePermission.Owner // Только владелец может изменять
    );

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        other.GetComponent<PlayerPortalHud>().PortalHud.SetActive(true);
        other.GetComponent<PlayerPortalHud>().localRegionId = regionId.Value;
        other.GetComponent<PlayerPortalHud>().TeleportationSwitchRegionLeft();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        other.GetComponent<PlayerPortalHud>().PortalHud.SetActive(false);
        other.GetComponent<PlayerPortalHud>().localRegionId = -1;
    }
}
