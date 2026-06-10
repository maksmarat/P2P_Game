using System.Collections;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using Network.Framework;
using UnityEngine.SceneManagement;

public class PlayerDeath : NetworkBehaviour
{
    private PlayerMovement pm;

    public GameObject ghostPrefab;

    private ulong anotherPlayerId;
    private bool isReviving = false;
    private float timerRevive = 0;
    public float timeRequiredForRevive = 5;
    public GameObject timerReviveImage;
    public Text timerReviveText;
    public TextMeshProUGUI lifeCountText;
    public Coroutine DPRcoroutine;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        pm = GetComponent<PlayerMovement>();
    }

    public IEnumerator PlayerRespawn()
    {
        switch (pm.classNumber)
        {
            case 0:
                GetComponent<ClassBase>().enabled = false;
                break;
            case 1:
                break;
            case 2:
                GetComponent<ClassTeleport>().enabled = false;
                break;
            case 3:
                break;
            default:
                break;
        }

        pm.enabled = false;
        pm.isRespawn = true;
        pm.invControl.enabled = false;
        pm.weapon.enabled = false;

        if (pm.LifeCount.Value <= 0)
        {
            CheckForGameEnd();
        }
        else
        {
            pm.respawnImage.SetActive(true);

            lifeCountText.text = "";
            for (int i = 0; i < pm.LifeCount.Value; i++) { lifeCountText.text += "♥"; }

            if (FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None).Length == 1)
            {
                for (int i = 0; i < 5; i++)
                {
                    pm.respawnText.text = "Ждать помощи бессмысленно";

                    yield return new WaitForSeconds(1);
                }
            }
            else
            {
                for (int i = 0; i < pm.respawnCd; i++)
                {
                    pm.respawnText.text = "Ожидание помощи в течении: " + (pm.respawnCd - i).ToString();

                    yield return new WaitForSeconds(1);
                }
            }

            if (pm.isRespawn) DeathPlayerRespawn();
        }
    }

    public void DeathPlayerRespawn()
    {
        StopCoroutine(DPRcoroutine);

        pm.hp = pm.hpMax * 0.2f;
        pm.armor = pm.armorMax * 0.5f;

        if (pm.isRespawn)
        {
            //в случае если игрока не успели возродить
            pm.LifeCount.Value--;

            lifeCountText.text = "";
            for (int i = 0; i < pm.LifeCount.Value; i++) { lifeCountText.text += "♥"; }

            pm.hp = pm.hpMax;
            pm.armor = pm.armorMax;
            transform.position = pm.respawnLocation;
            pm.invControl.DeleteAllInventory();
        }
        pm.respawnCd += pm.respawnCdRise;
        //respawnCdRise++;

        pm.armorRegenerationStart = false;

        pm.invControl.enabled = true;
        pm.weapon.enabled = true;
        pm.isRespawn = false;
        pm.enabled = true;
        switch (pm.classNumber)
        {
            case 0:
                GetComponent<ClassBase>().enabled = true;
                break;
            case 1:
                break;
            case 2:
                GetComponent<ClassTeleport>().enabled = true;
                break;
            case 3:
                break;
            default:
                break;
        }
        pm.respawnImage.SetActive(false);
    }

    private void Update()
    {
        if (!IsLocalPlayer) { return; }

        if (isReviving)
        {
            if (Input.GetKey(KeyCode.R))
            {
                timerRevive += Time.deltaTime;
                timerReviveText.text = ((int)timerRevive + 1).ToString();
                timerReviveImage.GetComponent<Image>().fillAmount = Mathf.Clamp01(timerRevive / timeRequiredForRevive);
            }
            else 
            { 
                timerRevive = 0;
                timerReviveText.text = "";
                timerReviveImage.GetComponent<Image>().fillAmount = 0;
            }

            if (timerRevive > timeRequiredForRevive)
            {
                pm.AnotherPlayerReviveRpc(anotherPlayerId);
                ClearVariables();
            }
        }

        if (Input.GetKeyDown(KeyCode.K))
        {
            PublicReturnHome();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && other?.GetComponent<PlayerMovement>()?.currentHP.Value <= 0)
        {
            anotherPlayerId = other.GetComponent<NetworkObject>().NetworkObjectId;
            isReviving = true;
            timerReviveImage.SetActive(true);
        }
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.tag == "Player" && anotherPlayerId == other.GetComponent<NetworkObject>().NetworkObjectId)
        {
            ClearVariables();
        }
    }

    public void ClearVariables()
    {
        anotherPlayerId = 0;
        isReviving = false;
        timerReviveImage.SetActive(false);
        timerRevive = 0;
    }

    private void CheckForGameEnd()
    {
        List<PlayerMovement> allPlayers = new();

        allPlayers.AddRange(FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None));

        int deadPlayers = 0;

        foreach (PlayerMovement temp_playerMovement in allPlayers)
        {
            if (temp_playerMovement.LifeCount.Value <= 0 && temp_playerMovement.currentHP.Value <= 0) { deadPlayers++; }
        }

        if (deadPlayers == allPlayers.Count)
        {
            // Все мертвы — завершение игры
            ReturnHomeRpc();
        }
        else
            BecomeGhostClient();
    }

    private void BecomeGhostClient()
    {
        var player = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId);

        if (ghostPrefab != null)
        {
            foreach (GhostMovement ghost in FindObjectsByType<GhostMovement>(FindObjectsSortMode.None))
            {
                if (ghost.GetComponent<NetworkObject>().OwnerClientId == player.GetComponent<NetworkObject>().OwnerClientId)
                    return;
            }
            SpawnGhostForPlayerRpc(player.GetComponent<NetworkObject>().OwnerClientId, transform.position);
        }

        // Убираем игрока под карту
        player.GetComponent<PlayerMovement>().enabled = false;
        player.transform.position = new Vector3(player.transform.position.x + 2000, player.transform.position.y + 500f, player.transform.position.z);
        player.GetComponent<Rigidbody>().useGravity = false;

        // Отключаем камеру
        if (Camera.main != null)
        {
            Camera.main.gameObject.SetActive(false);
        }
    }

    [Rpc(SendTo.Server)]
    public void SpawnGhostForPlayerRpc(ulong clientId, Vector3 position)
    {
        if (!IsServer) return;

        GameObject ghostInstance = Instantiate(ghostPrefab, position, Quaternion.identity);
        var networkObject = ghostInstance.GetComponent<NetworkObject>();

        // Спавним с передачей владения клиенту
        networkObject.SpawnAsPlayerObject(clientId, true);
    }

    [Rpc(SendTo.Server)]
    private void ReturnHomeRpc()
    {
        List<PlayerMovement> allPlayers = new();

        allPlayers.AddRange(FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None));

        int deadPlayers = 0;

        foreach (PlayerMovement temp_playerMovement in allPlayers)
        {
            if (temp_playerMovement.LifeCount.Value <= 0) { deadPlayers++; }
        }

        if (deadPlayers == allPlayers.Count)
        {
            if (IsHost)
            {
                ShowFinalStatsRpc(false);
            }
        }
    }

    [Rpc(SendTo.Everyone)]
    public void ShowFinalStatsRpc(bool isVictory)
    {
        BecomeGhostClient();

        StatsManager sm = FindAnyObjectByType<StatsManager>();
        sm.ShowFinalStats(PlayerMovement.LocalPlayerId, ConvertStatsToNetwork().ToArray());

        if (isVictory)
            sm.OnVictory();
        else
            sm.OnDefeat();
    }

    public List<float> ConvertStatsToNetwork()
    {
        List<float> list = new();
        var player = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId);
        PlayerStatsData psd = player.GetComponent<PlayerStatsTracker>().stats;

        StatisticsLoader.AddSessionStats(psd);

        list.Add(psd.totalDamageDealt);
        list.Add(psd.effectDamageDealt);
        list.Add(psd.damageAbsorbed);
        list.Add(psd.distanceTravelled);
        list.Add(psd.damageTaken);
        list.Add(psd.healingDone);
        list.Add(psd.enemiesKilled);
        list.Add(psd.damage_from_ExplosionAura);
        list.Add(psd.damage_from_Fire);
        list.Add(psd.damage_from_Poison);
        list.Add(psd.damage_from_Lightning);
        list.Add(psd.damage_to_EnemyBoss);
        list.Add(psd.player_lvl);
        //тут добавлять новые переменные из PlayerStatsData
        return list;
    }

    public void PublicReturnHome()
    {
        if (IsHost)
        {
            // Хост инициирует выход всех
            HostShutdownClientRpc();
            StartCoroutine(ShutdownHostRoutine());
        }
        else
        {
            StartCoroutine(ShutdownClientRoutine());
        }
    }

    [ClientRpc]
    private void HostShutdownClientRpc()
    {
        if (!IsHost) // клиенты (а не хост)
            StartCoroutine(ShutdownClientRoutine());
    }

    private IEnumerator ShutdownHostRoutine()
    {
        // Отключить всех клиентов корректно
        if (NetworkManager.Singleton.IsServer)
        {
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.ClientId == NetworkManager.Singleton.LocalClientId) continue;
                // NW_ServerManager.Instance.KickClient(client.ClientId); // если используется
            }
        }

        yield return new WaitForSeconds(0.5f);

        NW_NetworkManager.Instance.RequestDisconnect();
        yield return new WaitForEndOfFrame();
        NetworkManager.Singleton.Shutdown();

        yield return new WaitForSeconds(0.1f);
        SceneManager.LoadScene(0);
    }

    private IEnumerator ShutdownClientRoutine()
    {
        NW_NetworkManager.Instance.RequestDisconnect();
        yield return new WaitForEndOfFrame();
        NetworkManager.Singleton.Shutdown();
        SceneManager.LoadScene(0);
    }
}
