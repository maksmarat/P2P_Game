using UnityEngine;
using Unity.Netcode;

public class BossSpawnManager : NetworkBehaviour
{
    public GameObject spawnBossUI;
    public GameObject spawnBossUIPrefab;

    public GameObject bossPrefab;
    public int insertedArtifacts = 0;

    private Camera mainCamera;

    private void Start()
    {
        if (spawnBossUI != null) { spawnBossUI.SetActive(false); }

        mainCamera = Camera.main;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            mainCamera = Camera.main;
            LayerMask mask = LayerMask.GetMask("SpawnBoss");
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, mask))
            {
                spawnBossUI.SetActive(true);
            }
        }

    }

    public void SpawnBossTrue()
    {
        SpawnBossRpc();
        PublicDestroy();
    }

    public void PublicDestroy()
    {
        OnDestroyRpc();
    }

    [Rpc(SendTo.NotServer)]
    private void OnDestroyRpc()
    {
        if(!IsServer)
        {
            if (spawnBossUI != null) { Destroy(spawnBossUI); }
            Destroy(spawnBossUIPrefab);
            Destroy(this);
        }
    }

    [Rpc(SendTo.Server)]
    public void SpawnBossRpc()
    {
        bossPrefab.GetComponent<BossController>().insertedArtifacts = insertedArtifacts;

        var temp_bossPrefab = Instantiate(bossPrefab, new Vector3(10, -1, 10), Quaternion.identity);
        temp_bossPrefab.GetComponent<NetworkObject>().Spawn();


        if (spawnBossUI != null) { Destroy(spawnBossUI); }
        Destroy(spawnBossUIPrefab);
        Destroy(this);
    }

    public void SpawnBossFalse()
    {
        spawnBossUI.SetActive(false);
    }
}
