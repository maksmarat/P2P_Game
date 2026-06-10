using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class InventoryControl : NetworkBehaviour
{
    public GameObject generalInformation;

    public GameObject inventoryInformation;
    public GameObject inventoryObject;
    public GameObject disposableInventoryObject;
    public GameObject chipInventoryObject;
    public GameObject handsObject;
    private GameObject inventoryPartsObject;
    private List<GameObject> disposableInventoryPartsObjects = new List<GameObject>();
    private GameObject handsPartsObject;

    private List<Transform> inventoryСontent = new();
    private List<Transform> disposableInventoryСontent = new();
    private List<Transform> chipInventoryСontent = new();
    public int upgradeLevel;

    public Sprite inventoryObjectsSprite;

    public bool isOpen = false;

    private GameObject temp_other;

    public GameObject temp_weapon;
    public GameObject[] WeaponGameObject;
    public PlayerMovement pm;
    public PlayerWeapon pw;

    public int artifactCountInInventory = 0;

    // Start is called before the first frame update
    void Start()
    {
        FillArrays();

        ShowWeaponToAllRpc(pm.classNumber, 0, transform.parent.GetComponent<NetworkObject>().NetworkObjectId);
        StatusChangeHandPart(handsObject.transform.GetChild(0).GetChild(0).gameObject);

        inventoryСontent.AddRange(inventoryObject.transform.GetComponentsInChildren<Transform>());
        inventoryСontent.RemoveAt(0);
        disposableInventoryСontent.AddRange(disposableInventoryObject.transform.GetComponentsInChildren<Transform>());
        disposableInventoryСontent.RemoveAt(0);
        chipInventoryСontent.AddRange(chipInventoryObject.transform.GetComponentsInChildren<Transform>());
        chipInventoryСontent.RemoveAt(0);

        inventoryPartsObject = GameObject.FindGameObjectWithTag("inventoryPartsObject");
        handsPartsObject = GameObject.FindGameObjectWithTag("handsPartsObject");
    }

    private void FillArrays()
    {
        disposableInventoryPartsObjects.Clear();
        foreach (Transform child in disposableInventoryObject.transform)
        {
            disposableInventoryPartsObjects.Add(child.gameObject);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!IsLocalPlayer) { return; }

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            inventoryInformation.SetActive(!isOpen);
            generalInformation.SetActive(isOpen);
            isOpen = !isOpen;
        }

        for (int i = 0; i < disposableInventoryPartsObjects.Count; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                ActivateDisposableUpgrade(disposableInventoryPartsObjects[i]);
            }
        }

        //from floor to inventory
        if (Input.GetKeyDown(KeyCode.Mouse1))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            LayerMask mask = LayerMask.GetMask("Upgrade Weapon", "New Weapon", "Disposable Upgrade", "Chip", "Artifact");
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, mask))
            {
                temp_other = hit.collider.gameObject;

                if (CanTakeUpgrade(temp_other))
                {
                    var temp_tag = temp_other.tag;

                    switch (temp_tag)
                    {
                        case "Upgrade Weapon":
                            TryTakeUpgrade(temp_other);
                            break;
                        case "New Weapon":
                            TryTakeWeapon(temp_other);
                            break;
                        case "Disposable Upgrade":
                            TryTakeDisposableUpgrade(temp_other);
                            break;
                        case "Chip":
                            TryTakeChip(temp_other);
                            break;
                        case "Artifact":
                            TryTakeArtifact(temp_other);
                            break;
                        default:
                            break;
                    }
                }
            }
        }
    }

    private bool CanTakeUpgrade(GameObject obj)
    {
        return obj != null && Vector3.Distance(transform.position, obj.transform.position) < 5f;
    }

    private void TryTakeChip(GameObject obj)
    {
        GeneratedChip chip = obj.GetComponent<GeneratedChip>();

        foreach (Transform temp_chipInventoryPart in chipInventoryСontent)
        {
            var data = temp_chipInventoryPart.GetComponent<ChipInventoryData>();

            if (data.generatedModifiers.Count == 0)
            {
                // Обновляем иконку в инвентаре
                temp_chipInventoryPart.GetComponent<Image>().sprite = chip.sprite;

                data.generatedModifiers = new List<StatModifier>(chip.modifiers);
                data.targetType = chip.targetType;
                data.tier = chip.tier;

                temp_other = null;
                chip.PublicDestroy(); // уничтожаем оригинал на сцене
                break;
            }
        }
    }

    private void TryTakeUpgrade(GameObject obj)
    {
        UpgradeWeapon upgrade = obj.GetComponent<UpgradeWeapon>();
        UpgradeWeaponDefinition def = upgrade.upgradeWeaponDefinitions.Find(u => u.upgradeId == upgrade.upgradeInfo);

        foreach (Transform temp_inventoryPart in inventoryСontent)
        {
            var data = temp_inventoryPart.GetComponent<InventoryData>();

            if (data.upgradeInfo == 0)
            {
                Sprite sprite = def.levels[upgrade.upgradeLevel].sprite;
                temp_inventoryPart.GetComponent<Image>().sprite = sprite;
                data.upgradeInfo = upgrade.upgradeInfo;
                data.upgradeLevel = upgrade.upgradeLevel;

                temp_other = null;
                upgrade.PublicDestroy();
                break;
            }
        }
    }

    private void TryTakeDisposableUpgrade(GameObject obj)
    {
        DisposableUpgrade disposableUpgrade = obj.GetComponent<DisposableUpgrade>();

        foreach (Transform temp_disposableinventoryPart in disposableInventoryСontent)
        {
            var data = temp_disposableinventoryPart.GetComponent<InventoryData>();

            if (data.upgradeInfo == 0)
            {
                temp_disposableinventoryPart.GetComponent<Image>().sprite = disposableUpgrade.upgradeSprite[disposableUpgrade.disposableUpgradeInfo - 1];
                data.upgradeInfo = -disposableUpgrade.disposableUpgradeInfo;

                temp_other = null;
                disposableUpgrade.PublicDestroy();
                break;
            }
        }
    }

    private void TryTakeWeapon(GameObject obj)
    {
        NewWeapon weapon = obj.GetComponent<NewWeapon>();

        if (obj.transform.GetComponent<NewWeapon>().weaponClass != pm.classNumber) { return; }

        for (int i = 0; i < handsObject.transform.childCount; i++)
        {
            var ho = handsObject.transform.GetChild(i);
            HandpartData data = ho.GetComponent<HandpartData>();

            if (data.index == weapon.weaponInfo) { return; }

            if (data.index < 0)
            {
                ho.GetComponent<Image>().sprite = weapon.upgradeSprite[weapon.weaponClass * 3 + weapon.weaponInfo - 1];
                ho.gameObject.SetActive(true);
                data.index = weapon.weaponInfo;

                temp_other = null;
                weapon.PublicDestroy();
                break;
            }
        }
    }

    private void TryTakeArtifact(GameObject obj)
    {
        ArtifactController weapon = obj.GetComponent<ArtifactController>();

        FindAnyObjectByType<TimeOfDayControl>().ChangeArtifactCount(1);
        temp_other = null;
        weapon.PublicDestroy();
    }

    public void StatusChangeHandPart(GameObject weapon)
    {
        pw.currentBarrelIndex = 0;
        int classNumber = pm.classNumber;
        int index = weapon.transform.parent.GetComponent<HandpartData>().index;
        Color active_color = new Color(1, 0.6280499f, 0);
        Color disable_color = new Color(1, 0.0916364f, 0);

        if (temp_weapon != null)
        {
            if (temp_weapon != weapon)
            {
                weapon.SetActive(true);
                temp_weapon.SetActive(false);
                weapon.transform.parent.GetComponent<Image>().color = active_color;
                temp_weapon.transform.parent.GetComponent<Image>().color = disable_color;
                temp_weapon = weapon;
            }
            else
            {
                index = 0;
                weapon.SetActive(false);
                weapon.transform.parent.GetComponent<Image>().color = disable_color;
                temp_weapon = null;
            }

        }
        else
        {
            weapon.SetActive(true);
            weapon.transform.parent.GetComponent<Image>().color = active_color;
            temp_weapon = weapon;
        }

        ShowWeaponToAllRpc(classNumber, index, transform.parent.GetComponent<NetworkObject>().NetworkObjectId);
    }
    //показать выбранное оружие всем остальным игрокам
    [Rpc(SendTo.Everyone)]
    public void ShowWeaponToAllRpc(int classNumber, int index, ulong id)
    {
        foreach(InventoryControl temp_ic in FindObjectsByType<InventoryControl>(FindObjectsSortMode.None))
        {
            if (temp_ic.transform.parent.GetComponent<NetworkObject>().NetworkObjectId == id)
            {
                for (int i = 0; i < WeaponGameObject[classNumber].transform.childCount; i++)
                {
                    if (i == index)
                    {
                        WeaponGameObject[classNumber].transform.GetChild(i).gameObject.SetActive(true);
                        pw.weapon = WeaponGameObject[classNumber].transform.GetChild(i);
                        pw.OnWeaponChange();
                    }
                    else
                        WeaponGameObject[classNumber].transform.GetChild(i).gameObject.SetActive(false);
                }
            }
        }
    }
    //from inventory to hand
    public void From_InventoryPart_To_HandPart(GameObject weaponPart)
    {
        if (temp_weapon != null && weaponPart.GetComponent<InventoryData>().upgradeInfo != 0)
        {
            Transform[] temp_weaponPart = temp_weapon.transform.GetComponentsInChildren<Transform>();
            int temp_index = weaponPart.GetComponent<InventoryData>().upgradeInfo;
            int temp_level = weaponPart.GetComponent<InventoryData>().upgradeLevel;

            if (temp_index > 6 && temp_index < 11)
            {
                if (temp_weaponPart[1].gameObject.GetComponent<InventoryData>().upgradeInfo == 0)
                    SwapDataFromTwoGameObjects(temp_weaponPart[1].gameObject, weaponPart);

                return;
            }

            switch (WeaponGameObject[pm.classNumber].transform.GetChild(temp_weapon.transform.parent.GetComponent<HandpartData>().index).tag)
            {
                case "Melee Weapon":
                    break;
                case "Range Weapon":
                    if (temp_index == 1 || temp_index == 5 || temp_index == 6)
                    {
                        if (temp_index == 6)
                        {
                            pw.selectedWeapon.weapon_additional_magazineCapacity = (temp_level + 1) * pw.weapon_magazineCapacity / 3;
                            pw.magazineCapacityText.text = $"{pw.selectedWeapon.current_magazineCapacity} / {pw.weapon_magazineCapacity + pw.selectedWeapon.weapon_additional_magazineCapacity}";
                        }

                        for (int i = 2; i < temp_weaponPart.Length; i++)
                        {
                            if (temp_weaponPart[i].gameObject.GetComponent<InventoryData>().upgradeInfo == temp_index)
                            {
                                return;
                            }
                        }
                    }

                    for (int i = 2; i < temp_weaponPart.Length; i++)
                    {
                        if (temp_weaponPart[i].gameObject.GetComponent<InventoryData>().upgradeInfo == 0)
                        {
                            SwapDataFromTwoGameObjects(temp_weaponPart[i].gameObject, weaponPart);
                            break;
                        }
                    }
                    break;
                case "Laser Weapon":
                    if (temp_index != 6) { return; }

                    if (temp_index == 6)
                    {
                        pw.selectedWeapon.weapon_additional_magazineCapacity = (temp_level + 1) * pw.weapon_magazineCapacity / 3;
                        pw.magazineCapacityText.text = $"{pw.selectedWeapon.current_magazineCapacity} / {pw.weapon_magazineCapacity + pw.selectedWeapon.weapon_additional_magazineCapacity}";
                    }
                    for (int i = 2; i < temp_weaponPart.Length; i++)
                    {
                        if (temp_weaponPart[i].gameObject.GetComponent<InventoryData>().upgradeInfo == 0)
                        {
                            SwapDataFromTwoGameObjects(temp_weaponPart[i].gameObject, weaponPart);
                            break;
                        }
                    }
                    break;
            }
        }
    }
    //from hand to inventory
    public void From_HandPart_To_InventoryPart(GameObject weaponPart)
    {
        int temp_index = weaponPart.GetComponent<InventoryData>().upgradeInfo;

        foreach (Transform temp_inventoryPart in inventoryСontent)
        {
            if (temp_inventoryPart.gameObject.GetComponent<InventoryData>().upgradeInfo == 0)
            {
                if (temp_index == 6)
                {
                    pw.selectedWeapon.weapon_additional_magazineCapacity = 0;

                    if (pw.selectedWeapon.current_magazineCapacity > pw.weapon_magazineCapacity)
                        pw.selectedWeapon.current_magazineCapacity = pw.weapon_magazineCapacity;

                    pw.magazineCapacityText.text = $"{pw.selectedWeapon.current_magazineCapacity} / {pw.weapon_magazineCapacity + pw.selectedWeapon.weapon_additional_magazineCapacity}";
                }
                SwapDataFromTwoGameObjects(temp_inventoryPart.gameObject, weaponPart);
                break;
            }
        }
    }

    private void SwapDataFromTwoGameObjects(GameObject first, GameObject second)
    {
        if (!first.GetComponent<InventoryData>() || !second.GetComponent<InventoryData>()) { return; }
        first.GetComponent<InventoryData>().upgradeInfo = second.GetComponent<InventoryData>().upgradeInfo;
        first.GetComponent<InventoryData>().upgradeLevel = second.GetComponent<InventoryData>().upgradeLevel;
        first.GetComponent<Image>().sprite = second.GetComponent<Image>().sprite;
        second.GetComponent<Image>().sprite = inventoryObjectsSprite;
        second.GetComponent<InventoryData>().upgradeInfo = 0;
        second.GetComponent<InventoryData>().upgradeLevel = 0;
    }
    //активация одноразовых вещей (дополнять тут)
    public void ActivateDisposableUpgrade(GameObject weaponPart)
    {
        if (weaponPart == null || weaponPart.GetComponent<InventoryData>().upgradeInfo == 0) return;

        TimeOfDayControl todc = FindAnyObjectByType<TimeOfDayControl>();
        switch (weaponPart.GetComponent<InventoryData>().upgradeInfo)
        {
            case -1:
                if ((int)todc.currentState == 0)
                {
                    FindAnyObjectByType<TimeOfDayControl>().NightTime();
                    ClearDisposableUpgrade(weaponPart);
                }
                break;
            case -2:
                if ((int)todc.currentState == 1)
                {
                    FindAnyObjectByType<TimeOfDayControl>().DayTime();
                    ClearDisposableUpgrade(weaponPart);
                }
                break;
            case -3:
                pm.transform.position = pm.respawnLocation;
                ClearDisposableUpgrade(weaponPart);
                break;
            case -4:
                if (!pw.isDamageChange)
                {
                    StartCoroutine(pw.OnDamageChange(pw.bulletDamage, 20f));
                    ClearDisposableUpgrade(weaponPart);
                }
                break;
            case -5:
                if (!pm.isSphereShieldActive)
                {
                    StartCoroutine(pm.ActiveSphereShield(10));
                    ClearDisposableUpgrade(weaponPart);
                }
                break;
            default:
                break;
        }
    }

    public void ActivateChip(GameObject weaponPart)
    {
        ChipInventoryData cid = weaponPart.GetComponent<ChipInventoryData>();

        foreach (var mod in cid.generatedModifiers)
        {
            float value = (100 + mod.value) / 100f;
            switch (mod.stat)
            {
                case StatType.Speed:
                    pm.speed *= value;
                    break;
                case StatType.Health:
                    pm.hp += pm.hpMax * (value - 1);
                    pm.hpMax *= value;
                    break;
                case StatType.Armor:
                    pm.armor += pm.armorMax * (value - 1);
                    pm.armorMax *= value;
                    break;

                case StatType.BulletSpeed:
                    pw.bulletSpeed *= value;
                    break;
                case StatType.Damage:
                    pw.bulletDamage *= value;
                    pw.MeleeDamage *= value;
                    break;
                case StatType.CritChance:
                    pw.criticalChance += value - 1;
                    if (pw.criticalChance > 1)
                    {
                        pw.criticalDamage += pw.criticalChance - 1;
                        pw.criticalChance = 1;
                    }
                    break;
                case StatType.ShieldVampirism:
                    pw.shieldVampirism += (value - 1) / 10f;
                    break;
                case StatType.FireRate:
                    pw.cooldownFireScale *= value;
                    break;
                    // Добавь остальные статусы по необходимости
            }
        }

        Destroy(cid);
        weaponPart.AddComponent<ChipInventoryData>();
        weaponPart.GetComponent<Image>().sprite = inventoryObjectsSprite;
    }

    private void ClearDisposableUpgrade(GameObject weaponPart)
    {
        weaponPart.GetComponent<Image>().sprite = inventoryObjectsSprite;
        weaponPart.GetComponent<InventoryData>().upgradeInfo = 0;
        weaponPart.GetComponent<InventoryData>().upgradeLevel = 0;
    }

    public void DeleteAllInventory()
    {
        foreach (Transform temp_inventoryPart in inventoryСontent)
        {
            if (temp_inventoryPart.gameObject.GetComponent<InventoryData>().upgradeInfo != 0)
            {
                temp_inventoryPart.GetComponent<Image>().sprite = inventoryObjectsSprite;
                temp_inventoryPart.GetComponent<InventoryData>().upgradeInfo = 0;
                temp_inventoryPart.GetComponent<InventoryData>().upgradeLevel = 0;
            }
        }
        foreach (Transform temp_disposableinventoryPart in disposableInventoryСontent)
        {
            if (temp_disposableinventoryPart.gameObject.GetComponent<InventoryData>().upgradeInfo != 0)
            {
                temp_disposableinventoryPart.GetComponent<Image>().sprite = inventoryObjectsSprite;
                temp_disposableinventoryPart.GetComponent<InventoryData>().upgradeInfo = 0;
                temp_disposableinventoryPart.GetComponent<InventoryData>().upgradeLevel = 0;
            }
        }

        for (int i = 0; i < handsObject.transform.childCount; i++)
        {
            var ho = handsObject.transform.GetChild(i).GetChild(0);

            for (int c = 0; c < ho.childCount; c++)
            {
                if (ho.GetChild(c).GetComponent<InventoryData>().upgradeInfo != 0)
                {
                    ho.GetChild(c).GetComponent<Image>().sprite = inventoryObjectsSprite;
                    ho.GetChild(c).GetComponent<InventoryData>().upgradeInfo = 0;
                    ho.GetChild(c).GetComponent<InventoryData>().upgradeLevel = 0;
                }
            }
        }

        pw.selectedWeapon.weapon_additional_magazineCapacity = 0;

        if (pw.selectedWeapon.current_magazineCapacity > pw.weapon_magazineCapacity)
            pw.selectedWeapon.current_magazineCapacity = pw.weapon_magazineCapacity;

        pw.magazineCapacityText.text = $"{pw.selectedWeapon.current_magazineCapacity} / {pw.weapon_magazineCapacity + pw.selectedWeapon.weapon_additional_magazineCapacity}";
    }
}
