using System.Collections;
using UnityEngine;

public class LaserBeam : MonoBehaviour
{
    public float maxDistance = 50f;     // максимальная длина лазера
    public LayerMask hitMask;           // маска для проверки препятствий (например, стены, враги)
    public Transform laserVisual;       // объект, который визуализирует лазер (например, цилиндр)
    private CapsuleCollider col;

    [Header("Bullet Settings")]
    public float damage = 1f;
    public float criticalChance = 0f;
    public float criticalDamage = 1.8f;
    public float shieldVampirism = 1f;
    public BulletEffectType effectType = BulletEffectType.None;
    public ulong playerId;

    private void Awake()
    {
        col = GetComponent<CapsuleCollider>();
    }

    void Update()
    {
        UpdateLaser();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Enemy"))
        {
            StartCoroutine(OffCollider());
        }
    }

    private IEnumerator OffCollider()
    {
        yield return new WaitForSeconds(0.15f);
        col.enabled = false;
        yield return new WaitForSeconds(0.15f);
        OnCollider();
    }

    public void OnCollider()
    {
        if (col != null) { col.enabled = true; }
    }

    private void UpdateLaser()
    {
        // Стартовая позиция — точка излучателя (например, оружие игрока)
        Vector3 origin = transform.position;
        Vector3 direction = transform.up; // предполагаем, что лазер растянут по оси Y

        // Луч до препятствия
        if (Physics.Raycast(origin, direction, out RaycastHit hit, maxDistance, hitMask))
        {
            // Длина до препятствия
            float distance = hit.distance * 1.71f;
            // Масштабируем объект визуализации по Y
            laserVisual.localScale = new Vector3(
                laserVisual.localScale.x,
                distance,               // делим пополам, потому что объект растягивается в обе стороны от центра
                laserVisual.localScale.z
            );

            // Сдвигаем объект, чтобы он шёл от излучателя до препятствия
            laserVisual.localPosition = new Vector3(0, distance, 0);

            col.center = new Vector3(col.center.x, distance, col.center.z);
            col.height = distance * 2.2f;
        }
        else
        {
            // Если ничего не задели — лазер уходит на максимум
            float distance = maxDistance;
            laserVisual.localScale = new Vector3(laserVisual.localScale.x, distance / 2f, laserVisual.localScale.z);
            laserVisual.localPosition = new Vector3(0, distance / 2f, 0);
        }
    }
}
