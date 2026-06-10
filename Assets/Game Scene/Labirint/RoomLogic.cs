using UnityEngine;
using System.Collections.Generic;
using Unity.Netcode;

public class RoomLogic : NetworkBehaviour
{
    public RoomNode RoomNode;
    public RoomType Type;
    public Vector2Int GridPosition;
    public Dictionary<Direction, bool> Neighbors = new();
    public Direction[] dir;

    public GameObject[] doors;

    public void Setup(RoomNode node)
    {
        RoomNode = node;
        Type = node.Type;
        GridPosition = node.GridPosition;
    }

    public void NeighboorsCheck()
    {
        bool isAnyConnected = false;

        for (int i = 0; i < doors.Length; i++)
        {
            bool isConnected = Neighbors.ContainsKey(dir[i]);
            if (isConnected)
            {
                isAnyConnected = true;
                SetDoorRpc(i);
            }
        }

        if (!isAnyConnected)
        {
            gameObject.GetComponent<NetworkObject>().Despawn();
        }
    }

    [Rpc(SendTo.Everyone)]
    void SetDoorRpc(int number)
    {
        doors[number].SetActive(false);
    }
}
