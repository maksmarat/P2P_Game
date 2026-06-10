using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class PlayerWeapon : NetworkBehaviour
{
    private PlayerMeleeWeapon pw;
    public GameObject[] bullet;
    public GameObject secondBullet;
    private GameObject laserGameObject;
    public Transform weapon;
    public int currentBarrelIndex = 0;

    public float[] cooldownFire;
    public float cooldownFireScale;
    public Image[] cooldownFireImage;
    public TextMeshProUGUI magazineCapacityText;
    public bool cooldownFirst = true;
    private bool cooldownSecond = true;

    public bool isDamageChange = false;
    public bool isAutomaticShooting = true;
    private bool isShooting = false;

    public Camera Camera;
    public LayerMask groundLayer;

    public InventoryControl inv;

    [Header("Selected Weapon Settings")]
    public WeaponData selectedWeapon;

    public float weapon_bulletSpeed;
    public float weapon_damage;
    public float weapon_reloading = 2f;
    public int weapon_magazineCapacity = 15;

    private Vector3 lastSpawnPos;

    [Header("Bullet Settings (DO NOT CHANGE)")]
    public int bulletIndex;
    public float bulletSpeed;
    public float bulletDamage = 1f;
    public float MeleeDamage = 1f;

    public float criticalChance = 0f;
    public float criticalDamage = 1.8f;

    public float shieldVampirism = 1f;

    [Header("Gold Chips Info")]
    public bool alwaysCritOnPierce = false;

    void Start()
    {
        if (!IsLocalPlayer) { return; }

    }

    public IEnumerator OnDamageChange(float add_damage, float timer)
    {
        isDamageChange = true;
        bulletDamage += add_damage;
        yield return new WaitForSeconds(timer);
        bulletDamage -= add_damage;
        isDamageChange = false;
    }

    void Update()
    {
        if (!IsLocalPlayer) { return; }
        //if (inv.isOpen) { return; }

        if (isAutomaticShooting && Input.GetKeyDown(KeyCode.Mouse0) && !EventSystem.current.IsPointerOverGameObject())
        {
            isShooting = !isShooting;
        }

        if (Input.GetKey(KeyCode.R) && cooldownFirst)
        {
            StartWeaponReloading();
        }

        if (((Input.GetKey(KeyCode.Mouse0) && !EventSystem.current.IsPointerOverGameObject()) || (isAutomaticShooting && isShooting)) && cooldownFirst)
        {
            int temp_index = 0;
            if (inv.temp_weapon != null)
            {
                temp_index = inv.temp_weapon.transform.parent.GetComponent<HandpartData>().index;
            }
            //оружие из списка инвентаря[класс игрока] 
            if (temp_index < inv.WeaponGameObject[inv.pm.classNumber].transform.childCount)
            {
                cooldownFirst = false;
                Transform temp_weapon = inv.WeaponGameObject[inv.pm.classNumber].transform.GetChild(temp_index);
                //проверка является ли это оружие ближним
                switch (temp_weapon.tag)
                {
                    case "Melee Weapon":
                        if (temp_weapon.GetComponent<PlayerMeleeWeapon>())
                        {
                            pw = temp_weapon.GetComponent<PlayerMeleeWeapon>();

                            pw.damage = MeleeDamage;
                            pw.criticalDamage = criticalDamage;
                            pw.criticalChance = criticalChance;
                            pw.shieldVampirism = shieldVampirism;
                            temp_weapon.GetChild(0).GetComponent<Collider>().enabled = true;
                            float temp_cd = Mathf.Min(cooldownFireScale - 0.2f, 1.5f);
                            StartCoroutine(CooldownFire(cooldownFire[1] / temp_cd));

                            pw.PlayAttackAnimation(temp_cd);
                        }
                        break;
                    case "Range Weapon":
                        selectedWeapon.current_magazineCapacity--;
                        StartCoroutine(CooldownFire(cooldownFire[0] / cooldownFireScale));
                        RaycastHit hit;
                        Ray ray = Camera.ScreenPointToRay(Input.mousePosition);

                        if (Physics.Raycast(ray, out hit, Mathf.Infinity, groundLayer))
                        {
                            //апргейды на пуле
                           var (infoArray, levelArray) = TakeBulletUpgrade();

                            // Получаем текущий child
                            Transform shootPoint = weapon.GetChild(currentBarrelIndex);
                            while (shootPoint.gameObject.name != "GameObject")
                            {
                                currentBarrelIndex = (currentBarrelIndex + 1) % weapon.childCount;
                                shootPoint = weapon.GetChild(currentBarrelIndex);
                            }

                            // Стреляем из одной позиции
                            ShootFirstRpc(shootPoint.position, transform.rotation, infoArray, levelArray, bulletIndex, weapon_bulletSpeed * bulletSpeed, weapon_damage);

                            // Переходим к следующему child по кругу
                            currentBarrelIndex = (currentBarrelIndex + 1) % weapon.childCount;
                        }
                        break;
                    case "Laser Weapon":
                        LaserWeaponController lwc = GetComponent<LaserWeaponController>();
                        var (infoArray1, levelArray1) = TakeBulletUpgrade();
                        lwc.LaserShootRpc(infoArray1, levelArray1);
                        GetComponent<LaserWeaponController>().UseLaser();
                        break;
                    case "Paint Weapon":
                        Vector3 pos = GetMouseWorldPosition();
                        if (pos != Vector3.zero && (lastSpawnPos == Vector3.zero || Vector3.Distance(lastSpawnPos, pos) > 0.5f))
                        {
                            selectedWeapon.current_magazineCapacity--;
                            var (infoArray, levelArray) = TakeBulletUpgrade();
                            SpawnPaintRpc(pos, infoArray, levelArray, bulletIndex, weapon_damage);
                            lastSpawnPos = pos;
                        }
                        cooldownFirst = true;
                        if (selectedWeapon.current_magazineCapacity <= 0)
                        {
                            StartWeaponReloading();
                        }
                        break;
                }
            }
        }

        /*if (Input.GetKey(KeyCode.F) && cooldownSecond)
        {
            cooldownSecond = false;
            StartCoroutine(CooldownFireSecond(cooldownFire[2] / cooldownFireScale));
            RaycastHit hit;

            Ray ray = Camera.ScreenPointToRay(Input.mousePosition);

            if (Physics.Raycast(ray, out hit, Mathf.Infinity, groundLayer))
            {
                transform.LookAt(hit.point);
                transform.eulerAngles = new Vector3(90, transform.eulerAngles.y, transform.eulerAngles.z);

                ShootSecondRpc(transform.position, transform.rotation);
            }
        }*/
    }

    Vector3 GetMouseWorldPosition()
    {
        Ray ray = Camera.ScreenPointToRay(Input.mousePosition);

        // Проверяем, попали ли в пол
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, LayerMask.GetMask("Ground")))
        {
            Vector3 targetPoint = hit.point;

            // Создаём направление от игрока к точке
            Vector3 dir = (targetPoint - transform.position).normalized;
            float dist = Vector3.Distance(transform.position, targetPoint);

            // Проверяем, нет ли стены между игроком и точкой
            if (Physics.Raycast(transform.position, dir, out RaycastHit wallHit, dist, LayerMask.GetMask("Wall")))
            {
                // Есть стена → возвращаем Vector3.zero
                return Vector3.zero;
            }

            // Всё чисто → возвращаем точку
            return targetPoint;
        }

        return Vector3.zero;
    }


    //при изменении вида оружия в InventoryControl, здесь изменяем все данные связанные с типом оружия
    public void OnWeaponChange()
    {
        if (weapon.GetComponent<WeaponData>())
        {
            selectedWeapon = weapon.GetComponent<WeaponData>();
            bulletIndex = selectedWeapon.bulletIndex;
            weapon_bulletSpeed = selectedWeapon.bulletSpeed;
            cooldownFire[0] = selectedWeapon.cooldownFire;
            weapon_damage = selectedWeapon.weapon_damage;
            weapon_reloading = selectedWeapon.weapon_reloading;
            weapon_magazineCapacity = selectedWeapon.weapon_magazineCapacity;
        }

        magazineCapacityText.text = $"{selectedWeapon.current_magazineCapacity} / {weapon_magazineCapacity + selectedWeapon.weapon_additional_magazineCapacity}";
    }

    private (int[] info, int[] level) TakeBulletUpgrade()
    {
        List<int> bulletUpgradeInfo = new();
        List<int> bulletUpgradeLevel = new();

        if (inv.temp_weapon != null)
        {
            foreach (Transform weaponPart in inv.temp_weapon.transform.GetComponentsInChildren<Transform>())
            {
                if (weaponPart.GetComponent<InventoryData>() && weaponPart.GetComponent<InventoryData>().upgradeInfo != 0)
                {
                    bulletUpgradeInfo.Add(weaponPart.GetComponent<InventoryData>().upgradeInfo);
                    bulletUpgradeLevel.Add(weaponPart.GetComponent<InventoryData>().upgradeLevel);
                }
            }
        }
        return (bulletUpgradeInfo.ToArray(), bulletUpgradeLevel.ToArray());
    }

    [Rpc(SendTo.Everyone)]
    public void ShootFirstRpc(Vector3 position, Quaternion rotation, int[] bulletUpgradeInfo, int[] bulletUpgradeLevel, int bulletIndex, float bulletSpeed, float weaponDamage)
    {
        GameObject temp_bullet = Instantiate(bullet[bulletIndex], position, rotation);
        PlayerBullet pb = temp_bullet.GetComponent<PlayerBullet>();
        pb.localBulletUpgradeInfo.Clear();
        pb.localBulletUpgradeLevel.Clear();
        pb.localBulletUpgradeInfo.AddRange(bulletUpgradeInfo);
        pb.localBulletUpgradeLevel.AddRange(bulletUpgradeLevel);

        pb.speed = bulletSpeed;
        pb.damage = 0;

        if (!IsLocalPlayer) { return; }

        weaponDamage = Random.Range(weaponDamage * 0.9f, weaponDamage * 1.1f);
        pb.damage = bulletDamage * weaponDamage;
        pb.criticalDamage = criticalDamage;
        pb.criticalChance = criticalChance;
        pb.shieldVampirism = shieldVampirism;
        //Gold Chips Apply
        pb.alwaysCritOnPierce = alwaysCritOnPierce;
        pb.playerId = PlayerMovement.LocalPlayerId;
    }

    [Rpc(SendTo.Everyone)]
    void SpawnPaintRpc(Vector3 position, int[] bulletUpgradeInfo, int[] bulletUpgradeLevel, int bulletIndex, float weaponDamage)
    {
        GameObject paint = Instantiate(bullet[bulletIndex], position + Vector3.up * 0.01f, Quaternion.Euler(90, 0, 0));
        paint.transform.localScale = Vector3.one * Random.Range(0.8f, 1.2f);
        PaintDamage pd = paint.GetComponent<PaintDamage>();
        pd.localBulletUpgradeInfo.Clear();
        pd.localBulletUpgradeLevel.Clear();
        pd.localBulletUpgradeInfo.AddRange(bulletUpgradeInfo);
        pd.localBulletUpgradeLevel.AddRange(bulletUpgradeLevel);

        pd.damage = 0;

        Destroy(paint, 1.7f);
        if (!IsLocalPlayer) { return; }

        magazineCapacityText.text = $"{selectedWeapon.current_magazineCapacity} / {weapon_magazineCapacity + selectedWeapon.weapon_additional_magazineCapacity}";

        weaponDamage = Random.Range(weaponDamage * 0.9f, weaponDamage * 1.1f);
        pd.damage = bulletDamage * weaponDamage;
        pd.criticalDamage = criticalDamage;
        pd.criticalChance = criticalChance;
        pd.shieldVampirism = shieldVampirism;
        pd.playerId = PlayerMovement.LocalPlayerId;
    }

    [Rpc(SendTo.Everyone)]
    public void ShootSecondRpc(Vector3 position, Quaternion rotation)
    {
        GameObject temp_bullet = Instantiate(secondBullet, position, rotation);
        temp_bullet.transform.position += transform.up * 1.5f;
        if (!IsLocalPlayer) { temp_bullet.GetComponent<DynamiteWeapon>().local = false; }
    }

    private IEnumerator CooldownFire(float cooldownFire)
    {
        float elapsed = 0f;
        magazineCapacityText.text = $"{selectedWeapon.current_magazineCapacity} / {weapon_magazineCapacity + selectedWeapon.weapon_additional_magazineCapacity}";
        while (elapsed < cooldownFire)
        {
            elapsed += Time.deltaTime;
            cooldownFireImage[0].fillAmount = Mathf.Clamp01(elapsed / cooldownFire);
            yield return null;
        }

        cooldownFirst = true;

        if (selectedWeapon.current_magazineCapacity <= 0)
        {
            StartWeaponReloading();
        }
    }

    public void StartWeaponReloading()
    {
        if (cooldownFirst)
            StartCoroutine(WeaponReloading(weapon_reloading / Mathf.Max(1, cooldownFireScale / 2)));
    }

    private IEnumerator WeaponReloading(float fullReloadTime)
    {
        cooldownFirst = false;

        int startingMagazine = selectedWeapon.current_magazineCapacity;

        int bulletsToReload = weapon_magazineCapacity + selectedWeapon.weapon_additional_magazineCapacity - startingMagazine;

        if (bulletsToReload <= 0)
        {
            cooldownFirst = true;
            yield break;
        }

        // Считаем фактическое время перезарядки только недостающих пуль
        float partialReloadTime = fullReloadTime * (bulletsToReload / (float)(weapon_magazineCapacity + selectedWeapon.weapon_additional_magazineCapacity));
        float reloadStepTime = partialReloadTime / bulletsToReload;

        float elapsed = 0f;
        float nextBulletTime = reloadStepTime;
        int bulletsAdded = 0;

        // fillAmount будет анимироваться с 0 до 1 за partialReloadTime
        cooldownFireImage[0].fillAmount = 0f;

        while (elapsed < partialReloadTime)
        {
            elapsed += Time.deltaTime;

            // fillAmount от 0 до 1 по partialReloadTime
            cooldownFireImage[0].fillAmount = Mathf.Clamp01(elapsed / partialReloadTime);

            if (elapsed >= nextBulletTime && bulletsAdded < bulletsToReload)
            {
                selectedWeapon.current_magazineCapacity++;
                bulletsAdded++;
                nextBulletTime += reloadStepTime;
            }

            magazineCapacityText.text = $"{selectedWeapon.current_magazineCapacity} / {weapon_magazineCapacity + selectedWeapon.weapon_additional_magazineCapacity}";
            yield return null;
        }

        // Финализируем
        if (selectedWeapon.current_magazineCapacity > weapon_magazineCapacity + selectedWeapon.weapon_additional_magazineCapacity)
            selectedWeapon.current_magazineCapacity = weapon_magazineCapacity;

        magazineCapacityText.text = $"{selectedWeapon.current_magazineCapacity} / {weapon_magazineCapacity + selectedWeapon.weapon_additional_magazineCapacity}";
        cooldownFireImage[0].fillAmount = 1f;

        cooldownFirst = true;
    }

    private IEnumerator CooldownFireSecond(float cooldownFire)
    {
        float elapsed = 0f;

        while (elapsed < cooldownFire)
        {
            elapsed += Time.deltaTime;
            cooldownFireImage[1].fillAmount = Mathf.Clamp01(elapsed / cooldownFire);
            yield return null;
        }

        cooldownSecond = true;
    }
}
