using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DynamiteWeapon : MonoBehaviour
{
    public bool local = true;

    public float explosionRadius = 2f; // радиус вырезания отверстия

    private Renderer rend;
    private Color colorStart = Color.white;
    private Color colorEnd = Color.red;
    private float duration = 2f;
    private int pulses = 6;
    private float timeElapsed = 0f;

    void Start()
    {
        rend = GetComponent<Renderer>();
        Rigidbody rb = GetComponent<Rigidbody>();
        float force = 10f;

        rb.AddForce(transform.up * force, ForceMode.Impulse);
        rb.AddForce(Vector3.up * 1.5f, ForceMode.Impulse);
        rb.AddTorque(new Vector3(100f, 100f, 100f), ForceMode.Impulse);

        Destroy(gameObject, duration + 0.4f);

        StartCoroutine(TimerForBoom());
    }

    void Update()
    {
        timeElapsed += Time.deltaTime;

        if (timeElapsed <= duration)
        {
            float t = timeElapsed / duration;
            float oscillation = Mathf.Sin(t * Mathf.PI * pulses);
            float lerpValue = (oscillation + 1f) / 2f;
            rend.material.color = Color.Lerp(colorStart, colorEnd, lerpValue);
        }
        else
        {
            rend.material.color = colorStart;
            enabled = false;
        }
    }

    IEnumerator TimerForBoom()
    {
        yield return new WaitForSeconds(duration);

        // В момент взрыва
        //Explode();
    }

    void Explode()
    {
        Vector3 center = transform.position;
        int pointCount = 8;
        float radius = explosionRadius;

        // Точки по кругу
        Vector3[] circlePoints = new Vector3[pointCount];
        for (int i = 0; i < pointCount; i++)
        {
            float angle = i * Mathf.PI * 2f / pointCount;
            Vector3 point = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            circlePoints[i] = point;
        }

        // Ищем все объекты с MeshHoleCutter поблизости
        Collider[] colliders = Physics.OverlapSphere(center, radius + 1f);
        foreach (Collider col in colliders)
        {
            MeshHoleCutter cutter = col.GetComponent<MeshHoleCutter>();
            if (cutter != null)
            {
                Debug.Log(cutter.gameObject.name);
                cutter.CutHoleAt(circlePoints);
            }
        }
    }
}
