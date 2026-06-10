using UnityEngine;
using Unity.Netcode;
using System.Collections;
using System.Collections.Generic;

public class LaserWeaponController : NetworkBehaviour
{
    public float laserDamageScale = 0.03f;
    public Transform weapon;                  // оружие, у которого лазер Ч например, weapon.GetChild(0)
    public WeaponData selectedWeapon;         // твой скрипт с данными об оружии
    private GameObject laserGameObject;       // сам лазер
    private bool isLaserActive = false;
    private PlayerWeapon pw;

    [Header("Bullet Upgrade")]
    public List<int> localBulletUpgradeInfo = new();
    public List<int> localBulletUpgradeLevel = new();

    public int collisionWithWallCount = 0;
    public int collisionWithEnemyCount = 0;

    [Rpc(SendTo.Everyone)]
    public void LaserShootRpc(int[] bulletUpgradeInfo, int[] bulletUpgradeLevel)
    {
        LaserWeaponController lwc = GetComponent<LaserWeaponController>();
        lwc.localBulletUpgradeInfo.Clear();
        lwc.localBulletUpgradeLevel.Clear();
        lwc.localBulletUpgradeInfo.AddRange(bulletUpgradeInfo);
        lwc.localBulletUpgradeLevel.AddRange(bulletUpgradeLevel);
    }

    void Start()
    {
        pw = GetComponent<PlayerWeapon>();

        if (weapon != null && weapon.childCount > 0)
        {
            laserGameObject = weapon.GetChild(0).gameObject;
            laserGameObject.SetActive(false); // изначально выключен
        }

        if (!IsLocalPlayer) { return; }
        laserGameObject.GetComponent<LaserBeam>().playerId = PlayerMovement.LocalPlayerId;
    }

    private IEnumerator HandleLaserInput()
    {
        if (laserGameObject == null || selectedWeapon == null) yield break;

        LaserBeam pb = laserGameObject.GetComponent<LaserBeam>();
        pb.criticalDamage = pw.criticalDamage;
        pb.criticalChance = pw.criticalChance;
        pb.shieldVampirism = pw.shieldVampirism;

        if (localBulletUpgradeInfo.Count != 0)
        {
            if (localBulletUpgradeInfo[0] >= 7 && localBulletUpgradeInfo[0] <= 10)
            {
                pb.effectType = (BulletEffectType)(localBulletUpgradeInfo[0]);

                Color bulletColor = pb.effectType switch
                {
                    BulletEffectType.Fire => Color.red,
                    BulletEffectType.Poison => new Color(0.3f, 0.9f, 0.3f), // €д Ч зелЄный
                    BulletEffectType.Lightning => Color.yellow,
                    BulletEffectType.Ice => Color.cyan,
                    _ => Color.white
                };

                // ћен€ем цвет пули
                var renderer = pb.GetComponent<Renderer>(); // или MeshRenderer, TrailRenderer и т.п.
                if (renderer != null && renderer.material.HasProperty("_Color"))
                {
                    renderer.material.color = bulletColor;
                }
            }
        }

        float weaponDamage = selectedWeapon.weapon_damage;
        weaponDamage = Random.Range(weaponDamage * 0.9f, weaponDamage * 1.1f);
        pb.damage = pw.bulletDamage * weaponDamage;
        float add_damage = pb.damage * laserDamageScale;

        while (Input.GetMouseButton(0) && selectedWeapon.current_magazineCapacity > 0)
        {
            pb.damage += add_damage;
            // ≈сли Ћ ћ зажата и в магазине есть патроны
            if (!isLaserActive)
            {
                ActivateLaserRpc();
            }

            // расходуем патроны со временем (например, 1 в секунду)
            selectedWeapon.current_magazineCapacity -= 1;
            pw.magazineCapacityText.text = $"{selectedWeapon.current_magazineCapacity} / {pw.weapon_magazineCapacity + selectedWeapon.weapon_additional_magazineCapacity}";
            yield return new WaitForSeconds(0.2f);
        }

        GetComponent<PlayerWeapon>().cooldownFirst = true;

        if (selectedWeapon.current_magazineCapacity <= 0)
        {
            pw.StartWeaponReloading();
        }

        if (isLaserActive)
        {
            DeactivateLaserRpc();
        }
    }

    [Rpc(SendTo.Everyone)]
    private void ActivateLaserRpc()
    {
        isLaserActive = true;
        laserGameObject.SetActive(true);
        LaserBeam pb = laserGameObject.GetComponent<LaserBeam>();
        pb.OnCollider();
    }

    [Rpc(SendTo.Everyone)]
    private void DeactivateLaserRpc()
    {
        isLaserActive = false;
        laserGameObject.SetActive(false);
    }

    // эту функцию вызываешь в switch-case
    public void UseLaser()
    {
        StartCoroutine(HandleLaserInput());
    }
}
