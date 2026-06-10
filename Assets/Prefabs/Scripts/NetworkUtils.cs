using UnityEngine;
using Unity.Netcode;

public static class NetworkUtils
{
    public static GameObject GetPlayerByNetworkId(ulong id)
    {
        foreach (var player in GameObject.FindGameObjectsWithTag("Player"))
        {
            var netObj = player.GetComponent<NetworkObject>();
            if (netObj != null && netObj.NetworkObjectId == id)
                return player;
        }
        return null;
    }
}


