using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class ClassBase : NetworkBehaviour
{
    private PlayerMovement pm;
    private PlayerWeapon pw;
    private ulong playerId;
    public GameObject turretGameObject;
    public LayerMask PlayerLayer;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (!IsLocalPlayer) { return; }

        playerId = GetComponent<NetworkObject>().NetworkObjectId;
        pm = GetComponent<PlayerMovement>();
        pw = pm.weapon;
    }

    // Update is called once per frame
    void Update()
    {
        if (!IsLocalPlayer) { return; }

        if (Input.GetKeyDown(KeyCode.E) && pm.isCooldownEnd[1] && !pm.prints)
        {
            Ray ray = pm.Camera.ScreenPointToRay(Input.mousePosition);

            if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, PlayerLayer))
            {
                LayerMask checkMask = LayerMask.GetMask("Wall");
                Vector3 halfExtents = new Vector3(1f, 0.05f, 1f);

                if (Mathf.Abs(hit.point.y + 1.5f) < 0.1f && Physics.OverlapBox(hit.point + Vector3.up, halfExtents, Quaternion.identity, checkMask).Length == 0)
                {
                    if (Physics.Raycast(transform.position, (hit.point - transform.position).normalized, out RaycastHit rayHit, Vector3.Distance(transform.position, hit.point)) && rayHit.collider.CompareTag("Wall"))
                    {

                    }
                    else
                    {
                        turretGameObject.GetComponent<TurretController>().bulletDamage = pm.weapon.bulletDamage / 2;
                        CreateTurretRpc(hit.point + Vector3.up / 4, playerId);
                        StartCoroutine(IsButton_Cooldown(1));
                    }
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.Q) && pm.isCooldownEnd[2] && !pm.prints)
        {
            StartCoroutine(SecondButtonActive());
        }
    }

    IEnumerator SecondButtonActive()
    {
        pm.isCooldownEnd[2] = false;

        float cooldownFire = pw.cooldownFire[0] / 2;
        pw.cooldownFire[0] -= cooldownFire;

        float elapsed = 18f;

        while (elapsed > 0)
        {
            pw.selectedWeapon.current_magazineCapacity = pw.weapon_magazineCapacity + pw.selectedWeapon.weapon_additional_magazineCapacity;
            pw.magazineCapacityText.text = $"{pw.selectedWeapon.current_magazineCapacity} / {pw.weapon_magazineCapacity + pw.selectedWeapon.weapon_additional_magazineCapacity}";
            elapsed -= Time.deltaTime;
            pm.CooldownImage[2].fillAmount = Mathf.Clamp01(elapsed / 18f);
            yield return null;
        }

        if (pw.selectedWeapon.current_magazineCapacity > pw.weapon_magazineCapacity + pw.selectedWeapon.weapon_additional_magazineCapacity) { pw.selectedWeapon.current_magazineCapacity = pw.weapon_magazineCapacity + pw.selectedWeapon.weapon_additional_magazineCapacity; }
        pw.cooldownFire[0] += cooldownFire;
        pw.magazineCapacityText.text = $"{pw.selectedWeapon.current_magazineCapacity} / {pw.weapon_magazineCapacity + pw.selectedWeapon.weapon_additional_magazineCapacity}";

        StartCoroutine(IsButton_Cooldown(2));
    }

    [Rpc(SendTo.Server)]
    private void CreateTurretRpc(Vector3 position, ulong id)
    {
        var instance = Instantiate(turretGameObject, position, Quaternion.identity);
        instance.GetComponent<TurretController>().playerId = id;
        instance.GetComponent<NetworkObject>().Spawn();
    }

    IEnumerator IsButton_Cooldown(int number)
    {
        pm.isCooldownEnd[number] = false;
        float elapsed = 0;

        while (elapsed < pm.CooldownCount[number])
        {
            elapsed += Time.deltaTime;
            pm.CooldownImage[number].fillAmount = Mathf.Clamp01(elapsed / pm.CooldownCount[number]);
            yield return null;
        }

        pm.isCooldownEnd[number] = true;
    }
}
