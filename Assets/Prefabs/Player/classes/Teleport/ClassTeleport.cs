using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class ClassTeleport : NetworkBehaviour
{
    private PlayerMovement pm;

    public GameObject teleportPointGameObject;
    public Vector3 teleportPointActive = Vector3.zero;
    public LayerMask PlayerLayer;
    // Start is called before the first frame update
    void Start()
    {
        if (!IsLocalPlayer) { return; }

        pm = GetComponent<PlayerMovement>();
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
                // ѕроверка, что точка "на полу" (или на нужной высоте)
                if (Mathf.Abs(hit.point.y + 1.5f) < 0.1f)
                {
                    LayerMask wallMask = LayerMask.GetMask("Wall");

                    // ѕроверка: нет ли стены в самой целевой точке
                    Vector3 halfExtents = new Vector3(1f, 0.05f, 1f);
                    bool wallAtTarget = Physics.OverlapBox(hit.point + Vector3.up, halfExtents, Quaternion.identity, wallMask).Length > 0;

                    // ѕроверка: есть ли стена между игроком и точкой назначени€
                    bool wallInBetween = Physics.Raycast(transform.position, (hit.point - transform.position).normalized, out RaycastHit rayHit, Vector3.Distance(transform.position, hit.point), wallMask);

                    if (!wallAtTarget && !wallInBetween)
                    {
                        StartCoroutine(IsButton_Cooldown(1));
                        transform.position = new Vector3(hit.point.x, transform.position.y, hit.point.z);
                    }
                }
            }

        }

        if (Input.GetKeyDown(KeyCode.Q) && pm.isCooldownEnd[2] && !pm.prints)
        {
            if (teleportPointActive != Vector3.zero)
            {
                DestroyTeleportPointRpc(teleportPointActive);
                transform.position = new Vector3(teleportPointActive.x, transform.position.y, teleportPointActive.z); ;
                teleportPointActive = Vector3.zero;
                StartCoroutine(IsButton_Cooldown(2));
            }
            else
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
                            teleportPointActive = hit.point;
                            CreateTeleportPointRpc(hit.point);
                        }
                    }
                }
            }
        }
    }

    [Rpc(SendTo.Everyone)]
    private void CreateTeleportPointRpc(Vector3 position)
    {
        Instantiate(teleportPointGameObject, position, Quaternion.identity);
    }

    [Rpc(SendTo.Everyone)]
    public void DestroyTeleportPointRpc(Vector3 position)
    {
        foreach(var clone in GameObject.FindGameObjectsWithTag("TeleportPointGameObject"))
        {
            if (Vector3.Distance(position, clone.transform.position) < 0.1f)
            {
                Destroy(clone);
                break;
            }
        }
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
