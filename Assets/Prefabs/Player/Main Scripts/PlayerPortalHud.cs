using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using TMPro;

public class PlayerPortalHud : NetworkBehaviour
{
    public GameObject PortalHud;
    private int regionId = 1;

    public int localRegionId = -1;

    public List<List<Vector2Int>> groundPoints;

    public void TeleportationInRegion()
    {
        bool valid = false;
        for (int attempts = 0; attempts < 80 && !valid; attempts++)
        {
            Vector2Int pos = groundPoints[regionId][Random.Range(0, groundPoints[regionId].Count)];
            Vector3 position = new Vector3(pos.x + Random.Range(-1f, 1f), 0, pos.y + Random.Range(-1f, 1f));

            Vector3 halfExtents = transform.localScale;

            if (!Physics.CheckBox(position, halfExtents))
            {
                ClassTeleport ct = GetComponent<ClassTeleport>();
                if (ct.isActiveAndEnabled)
                {
                    ct.DestroyTeleportPointRpc(ct.teleportPointActive);
                    ct.teleportPointActive = Vector3.zero;
                }
                transform.position = position;
                PortalHud.SetActive(false);
                break;
            }
        }
    }

    public void TeleportationSwitchRegionLeft()
    {
        do
        {
            regionId--;
            if (regionId < 0)
                regionId = groundPoints.Count - 1;
        }
        while (regionId == localRegionId);

        var text = PortalHud.transform.GetChild(0).GetComponentInChildren<TextMeshProUGUI>();
        text.text = "Телепортация в регион " + regionId.ToString();
    }

    public void TeleportationSwitchRegionRight()
    {
        do
        {
            regionId++;
            if (regionId >= groundPoints.Count)
                regionId = 0;
        }
        while (regionId == localRegionId);

        var text = PortalHud.transform.GetChild(0).GetComponentInChildren<TextMeshProUGUI>();
        text.text = "Телепортация в регион " + regionId.ToString();
    }
}
