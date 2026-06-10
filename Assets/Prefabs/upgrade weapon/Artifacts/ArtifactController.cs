using UnityEngine;
using Unity.Netcode;

public class ArtifactController : NetworkBehaviour
{
    public void PublicDestroy()
    {
        OnDestroyRpc();
    }

    [Rpc(SendTo.Everyone)]
    private void OnDestroyRpc()
    {
        gameObject.GetComponent<Collider>().enabled = false;

        foreach (var child in gameObject.GetComponentsInChildren<MeshRenderer>())
            child.enabled = false;

        if (IsServer)
            gameObject.GetComponent<NetworkObject>().Despawn();
    }
}
