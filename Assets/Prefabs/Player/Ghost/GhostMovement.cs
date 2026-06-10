using UnityEngine;
using Unity.Netcode;

public class GhostMovement : NetworkBehaviour
{
    public float speed = 5f;
    public GameObject cam;

    private Rigidbody rb;

    private void Start()
    {
        if (!IsLocalPlayer) { return; }

        rb = GetComponent<Rigidbody>();
        cam.SetActive(true);
    }

    private void FixedUpdate()
    {
        if (!IsLocalPlayer) { return; }

        float moveHorizontal = Input.GetAxis("Horizontal");
        float moveVertical = Input.GetAxis("Vertical");

        Vector3 movement = new Vector3(moveVertical, 0.0f, -moveHorizontal);
        rb.MovePosition(rb.position + movement * speed * Time.fixedDeltaTime);
    }
}