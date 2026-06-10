using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PaintDamage : MonoBehaviour
{
    private SphereCollider col;

    [Header("Bullet Settings")]
    public float damage = 1f;
    public float criticalChance = 0f;
    public float criticalDamage = 1.8f;
    public float shieldVampirism = 1f;
    public BulletEffectType effectType = BulletEffectType.None;
    public ulong playerId;

    [Header("Bullet Upgrade")]
    public List<int> localBulletUpgradeInfo = new();
    public List<int> localBulletUpgradeLevel = new();

    public int collisionWithWallCount = 0;
    public int collisionWithEnemyCount = 0;

    private void Start()
    {
        col = GetComponent<SphereCollider>();
        StartCoroutine(OffCollider());

        if (localBulletUpgradeInfo.Count != 0)
        {
            if (localBulletUpgradeInfo[0] >= 7 && localBulletUpgradeInfo[0] <= 10)
            {
                effectType = (BulletEffectType)(localBulletUpgradeInfo[0]);

                Color bulletColor = effectType switch
                {
                    BulletEffectType.Fire => Color.red,
                    BulletEffectType.Poison => new Color(0.3f, 0.9f, 0.3f), // €д Ч зелЄный
                    BulletEffectType.Lightning => Color.yellow,
                    BulletEffectType.Ice => Color.cyan,
                    _ => Color.white
                };

                // ћен€ем цвет пули
                var renderer = GetComponent<Renderer>(); // или MeshRenderer, TrailRenderer и т.п.
                if (renderer != null && renderer.material.HasProperty("_Color"))
                {
                    renderer.material.color = bulletColor;
                }
            }
        }
    }

    private IEnumerator OffCollider()
    {
        yield return new WaitForSeconds(0.25f);
        col.enabled = false;
    }
}
