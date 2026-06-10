using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class ConnectionWithTriggers : NetworkBehaviour
{
    private GameObject temp_other;
    private bool isTriggerActive;

    private void Update()
    {
        if (!IsLocalPlayer) { return; }

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (temp_other && isTriggerActive)
            {
                temp_other.GetComponent<CubeController>().RotateCubeServerRpc(Random.Range(1, 6));
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "cube")
        {
            isTriggerActive = true;
            temp_other = other.gameObject;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.tag == "cube")
        {
            isTriggerActive = false;
            temp_other = null;
        }
    }
}
