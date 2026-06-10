using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BulletEffectType
{
    None = 0,
    Fire = 7,
    Ice = 8,
    Lightning = 9,
    Poison = 10
}

public class PlayerBullet : MonoBehaviour
{
    [Header("Bullet Settings")]
    public float speed = 5f;
    public float damage = 1f;
    public float criticalChance = 0f;
    public float criticalDamage = 1.8f;
    public float shieldVampirism = 1f;
    public BulletEffectType effectType = BulletEffectType.None;
    public ulong playerId;
    
    private bool isDestroy = false;
    private float lookY;
    private GameObject temp_enemy;

    [Header("Bullet Upgrade")]
    public List<int> localBulletUpgradeInfo = new();
    public List<int> localBulletUpgradeLevel = new();

    public int collisionWithWallCount = 0;
    public int collisionWithEnemyCount = 0;

    private float rotationSpeed = 4;

    [Header("Gold Chips Info")]
    public bool alwaysCritOnPierce = false;
    private float temp_criticalChance = 0f;

    void Start()
    {
        Destroy(gameObject, 10f);

        lookY = transform.position.y;
        temp_criticalChance = criticalChance;

        if (localBulletUpgradeInfo.Count != 0)
        {
            if (localBulletUpgradeInfo[0] >= 7 && localBulletUpgradeInfo[0] <= 10)
            {
                effectType = (BulletEffectType)(localBulletUpgradeInfo[0]);

                Color bulletColor = effectType switch
                {
                    BulletEffectType.Fire => Color.red,
                    BulletEffectType.Poison => new Color(0.3f, 0.9f, 0.3f), // яд — зелёный
                    BulletEffectType.Lightning => Color.yellow,
                    BulletEffectType.Ice => Color.cyan,
                    _ => Color.white
                };

                // Меняем цвет пули
                var renderer = GetComponent<Renderer>(); // или MeshRenderer, TrailRenderer и т.п.
                if (renderer != null && renderer.material.HasProperty("_Color"))
                {
                    renderer.material.color = bulletColor;
                }
            }
        }

        StartCoroutine(IfAfk());

        CheckIsAim();
    }

    private void CheckIsAim()
    {
        temp_enemy = null;
        GetComponent<BoxCollider>().enabled = false;

        for (int i = collisionWithWallCount + collisionWithEnemyCount; i < localBulletUpgradeInfo.Count; i++)
        {
            if (localBulletUpgradeInfo[i] == 1 || localBulletUpgradeInfo[i] == 2 || localBulletUpgradeInfo[i] == 11 || localBulletUpgradeInfo[i] == 3) { break; }
            if (localBulletUpgradeInfo[i] == 5)
            {
                GetComponent<BoxCollider>().enabled = true;
                break;
            }
        }
    }

    private IEnumerator IfAfk()
    {
        Vector3 temp_position = transform.position;
        yield return new WaitForSeconds(0.5f);
        if (transform.position == temp_position)
            Destroy(gameObject);

        StartCoroutine(IfAfk());
    }

    // Update is called once per frame
    void Update()
    {
            transform.position += transform.up * speed * Time.deltaTime;

        if (transform.position.y != lookY && !transform.GetComponent<Rigidbody>().useGravity)
            transform.position = new Vector3(transform.position.x, lookY, transform.position.z);

        if (temp_enemy && temp_enemy.activeSelf)
        {
            // Направление к цели
            Vector3 direction = temp_enemy.transform.position - transform.position;
            direction.y = 0f; // Игнорируем поворот по высоте, если нужно

            // Желаемая ориентация
            Quaternion targetRotation = Quaternion.LookRotation(direction);

            // Ограничиваем только нужные оси (например, поворот только по Y)
            targetRotation = Quaternion.Euler(90f, targetRotation.eulerAngles.y, targetRotation.eulerAngles.z);

            // Плавный поворот
            rotationSpeed *= 1.01f; // Увеличь значение для более быстрого поворота
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
        }

    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Enemy"))
        {
            temp_enemy = other.gameObject;
            GetComponent<BoxCollider>().enabled = false;
        }
    }

    public void OnCollisionWithWall(Collision collision)
    {
        for (int i = 0; i < 2; i++)
        {
            collisionWithWallCount++;
            if (collisionWithWallCount > localBulletUpgradeInfo.Count)
            {
                Destroy(gameObject);
                break;
            }
                

            switch (localBulletUpgradeInfo[collisionWithWallCount - 1])
            {
                case 0:
                    isDestroy = true;
                    break;
                case 2:
                    //отскок пули от стены
                    i = 2;
                    SendMessage("OnBulletBounceCollision", collision, SendMessageOptions.DontRequireReceiver);
                    CheckIsAim();
                    break;
                case 4:
                    //взрыв пули об стену
                    i = 0;
                    SendMessage("OnBulletExplosionCollision", localBulletUpgradeLevel[collisionWithWallCount - 1], SendMessageOptions.DontRequireReceiver);
                    break;
                default:
                    i = 0;
                    break;
            }
        }

        if (isDestroy)
            Destroy(gameObject);
    }

    public void OnCollisionWithEnemy(GameObject enemy)
    {
        for (int i = 0; i < 2; i++)
        {
            collisionWithEnemyCount++;
            if (collisionWithEnemyCount > localBulletUpgradeInfo.Count)
            {
                Destroy(gameObject);
                break;
            }

            if (alwaysCritOnPierce)
            {
                criticalChance = temp_criticalChance;
            }

            switch (localBulletUpgradeInfo[collisionWithEnemyCount - 1])
            {
                case 0:
                    isDestroy = true;
                    break;
                case 1:
                    //мультиплай пуль об врага
                    i = 2;
                    SendMessage("OnBulletMultiplierCollision", enemy, SendMessageOptions.DontRequireReceiver);
                    break;
                case 3:
                    //пролет пуль через врага (пробитие)
                    if (alwaysCritOnPierce) 
                    {
                        temp_criticalChance = criticalChance;
                        criticalChance = 1; 
                    }
                    i = 2;
                    transform.position += transform.up * Mathf.Max(enemy.transform.localScale.x, enemy.transform.localScale.z);
                    CheckIsAim();
                    break;
                case 11:
                    // возрат пули от врага к игроку
                    i = 2;
                    transform.Rotate(0, 0, 180);
                    transform.position += transform.up * Mathf.Max(enemy.transform.localScale.x, enemy.transform.localScale.z);
                    CheckIsAim();
                    break;
                default:
                    i = 0;
                    break;
            }
        }

        if (isDestroy)
            Destroy(gameObject);
    }
}
