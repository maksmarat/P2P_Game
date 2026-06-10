using System.Collections;
using UnityEngine;

public class KillAuraLevelUp : MonoBehaviour
{
    public float speed = 0.1f;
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
        while (transform.localScale.x < 50)
        {
            transform.localScale *= 1 + Time.deltaTime * 10f;
            yield return new WaitForSeconds(speed);
        }
        Destroy(gameObject);
    }
}
