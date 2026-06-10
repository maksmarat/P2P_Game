using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class StartZone : NetworkBehaviour
{
    private List<GameObject> players = new();
    public GameObject safeZone;

    public GameObject bossWeakening;

    public GameObject SpawnBoss_btn;

    private void Start()
    {
        players.AddRange(GameObject.FindGameObjectsWithTag("Player"));
    }


    // Update is called once per frame
    void Update()
    {
        foreach (var player in players)
        {
            if (Mathf.Abs(player.transform.position.x) > 15 || Mathf.Abs(player.transform.position.z) > 15) { PublicDestroyRpc(); }
        }
    }

    [Rpc(SendTo.Everyone)]
    private void PublicDestroyRpc()
    {
        if (IsServer) { FindAnyObjectByType<EnemySpawn>().WaitForStart(); }
        if (IsServer) { FindAnyObjectByType<TimeOfDayControl>().WaitForStart(); }

        Destroy(safeZone);

        if (IsServer)
        {
            var temp_SpawnBoss_btn = Instantiate(SpawnBoss_btn, new Vector3(0, -0.5f, 0), SpawnBoss_btn.transform.rotation);
            temp_SpawnBoss_btn.GetComponent<NetworkObject>().Spawn();

            for (int i = 0; i < 7; i++)
            {
                if (i == 3) { continue; }

                var temp_bossWeakening = Instantiate(bossWeakening, new Vector3(0, -0.5f, 0), Quaternion.Euler(0, -30 - 20 * i,0));
                temp_bossWeakening.GetComponent<NetworkObject>().Spawn();
            }
        }

        Destroy(this);
    }
}
