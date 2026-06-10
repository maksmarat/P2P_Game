using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExplosionBullet : MonoBehaviour
{
    public float damage;
    public float radius;
    public ulong playerId;
    // Start is called before the first frame update
    void Start()
    {
        StartCoroutine(SphereIncrease());
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    IEnumerator SphereIncrease()
    {
        while (transform.localScale.x < radius)
        {
            transform.localScale *= 1 + Time.deltaTime * 10f;
            yield return new WaitForSeconds(0.001f);
        }
        Destroy(gameObject);
    }
}
