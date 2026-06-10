using Unity.Netcode;
using UnityEngine;

public class NetworkObjectRigidbody : NetworkBehaviour
{
    private Rigidbody rb;

    private Collision col;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, -9.8f, rb.linearVelocity.z);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            col = collision;
            UpdatePhysicsRpc();
        }
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void UpdatePhysicsRpc()
    {
        rb.linearVelocity = (transform.position - col.transform.position).normalized * 5;
    }
}
