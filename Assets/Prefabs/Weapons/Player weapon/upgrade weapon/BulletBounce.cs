using UnityEngine;

public class BulletBounce : MonoBehaviour
{ 
    public void OnBulletBounceCollision(Collision collision)
    {
        Vector3 surfaceNormal = collision.contacts[0].normal;
        Vector3 reflectedVelocity = Vector3.Reflect(transform.up, surfaceNormal);
        transform.up = reflectedVelocity;
        transform.LookAt(transform.position + reflectedVelocity);
        transform.eulerAngles += new Vector3(90, 0, 0);
    }
}
