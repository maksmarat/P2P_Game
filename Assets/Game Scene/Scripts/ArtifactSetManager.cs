using UnityEngine;
using Unity.Netcode;

public class ArtifactSetManager : NetworkBehaviour
{
    [Header("Ready Material")]
    public Material ArtifactSetMaterial;

    private Camera mainCamera;
    private TimeOfDayControl tdc;
    private BossSpawnManager bsm;
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public override void OnNetworkSpawn()
    {
        mainCamera = Camera.main;
        tdc = FindAnyObjectByType<TimeOfDayControl>();

        if (IsServer)
            bsm = FindAnyObjectByType<BossSpawnManager>();
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            mainCamera = Camera.main;
            LayerMask mask = LayerMask.GetMask("ArtifactManager");
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, mask))
            {
                if (tdc.globalArtifactCount.Value > 0)
                {
                    CheckArtifactCountRpc();
                }
            }
        }
    }

    [Rpc(SendTo.Server)]
    private void CheckArtifactCountRpc()
    {
        if (IsServer)
        {
            if (tdc.globalArtifactCount.Value > 0)
            {
                tdc.ChangeArtifactCount(-1);
                bsm.insertedArtifacts++;
                ChangeArtifactSetRpc();
            }
        }
    }

    [Rpc(SendTo.Everyone)]
    private void ChangeArtifactSetRpc()
    {
        gameObject.GetComponentInChildren<MeshRenderer>().material = ArtifactSetMaterial;
        Destroy(this);
    }
}
