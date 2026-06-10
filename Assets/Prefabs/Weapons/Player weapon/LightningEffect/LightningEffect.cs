using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LightningEffect : MonoBehaviour
{
    public float duration = 0.2f;              // Время жизни эффекта
    public int segmentsPerArc = 12;            // Кол-во сегментов между двумя точками
    public float offsetAmount = 0.3f;          // Максимальное отклонение (зигзаг)

    private LineRenderer line;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
    }

    /// <summary>
    /// Рисует цепную молнию по точкам с шумом
    /// </summary>
    public void DrawLightning(List<Vector3> chainPoints)
    {
        List<Vector3> allPoints = new List<Vector3>();

        for (int i = 0; i < chainPoints.Count - 1; i++)
        {
            Vector3 start = chainPoints[i];
            Vector3 end = chainPoints[i + 1];
            allPoints.AddRange(GenerateNoisyPath(start, end));
        }

        line.positionCount = allPoints.Count;
        line.SetPositions(allPoints.ToArray());

        Destroy(gameObject, duration);
    }

    /// <summary>
    /// Генерирует отрезок с шумом (между двумя точками)
    /// </summary>
    private List<Vector3> GenerateNoisyPath(Vector3 start, Vector3 end)
    {
        List<Vector3> points = new List<Vector3>();

        for (int i = 0; i <= segmentsPerArc; i++)
        {
            float t = i / (float)segmentsPerArc;
            Vector3 point = Vector3.Lerp(start, end, t);

            // Добавляем шум
            Vector3 direction = end - start;
            Vector3 perpendicular = Vector3.Cross(direction.normalized, Vector3.up).normalized;
            float noise = Mathf.PerlinNoise(Time.time * 10f + i, 0f) * 2f - 1f;
            point += perpendicular * noise * offsetAmount;

            points.Add(point);
        }

        return points;
    }
}
