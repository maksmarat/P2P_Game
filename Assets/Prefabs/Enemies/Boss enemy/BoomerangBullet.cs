using UnityEngine;
using System.Collections;

public class BoomerangBullet : MonoBehaviour
{
    public float travelTime = 1.5f; // врем€ полета в одну сторону
    public float arcHeight = 2f;    // высота дуги

    private Vector3 startPoint;
    private Vector3 endPoint;
    private Vector3 controlPoint;
    private bool returning = false;
    private float t = 0f;

    public void Initialize(Vector3 targetPosition)
    {
        startPoint = transform.position;
        endPoint = targetPosition;

        //  онтрольна€ точка (сдвигаем в сторону, чтобы получилась дуга)
        Vector3 midPoint = (startPoint + endPoint) / 2f;
        controlPoint = midPoint + Vector3.up * arcHeight + Random.insideUnitSphere * 1.5f;
    }

    private void Update()
    {
        t += Time.deltaTime / travelTime;

        if (!returning)
        {
            // ƒвижение туда
            Vector3 m1 = Vector3.Lerp(startPoint, controlPoint, t);
            Vector3 m2 = Vector3.Lerp(controlPoint, endPoint, t);
            transform.position = Vector3.Lerp(m1, m2, t);

            if (t >= 1f)
            {
                t = 0f;
                returning = true;

                // ћен€ем местами начало и конец
                Vector3 temp = startPoint;
                startPoint = endPoint;
                endPoint = temp;
            }
        }
        else
        {
            // ƒвижение обратно
            Vector3 m1 = Vector3.Lerp(startPoint, controlPoint, t);
            Vector3 m2 = Vector3.Lerp(controlPoint, endPoint, t);
            transform.position = Vector3.Lerp(m1, m2, t);

            if (t >= 1f)
            {
                Destroy(gameObject); // закончили цикл
            }
        }
    }
}
