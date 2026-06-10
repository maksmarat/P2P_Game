using UnityEngine;
using Steamworks;
using Unity.Netcode;
using System.Threading.Tasks;
using TMPro;
using System.Collections.Generic;
using System.Collections;

public class PlayerInfo : NetworkBehaviour
{
    public Dictionary<ulong, int> clientIdToIndex = new Dictionary<ulong, int>();
    private int nextAvailableIndex = 1;

    [Header("UI Prefab & Parent")]
    public GameObject prefabInstance;
    public Transform prefabInstanceParent;

    [Header("Ready Sprites")]
    public Sprite readySprite;
    public Sprite notReadySprite;

    private UnityEngine.UI.Image avatarInfo;
    private TextMeshProUGUI nameInfo;
    private TextMeshProUGUI levelInfo;

    private Texture2D texture2D;

    public bool isReady = true;

    private void Start()
    {
        if (!IsServer) return;


    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += ClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += ClientDisconnected;
            TakeProfileServerRpc();
        }
    }

    protected new void OnDestroy()
    {
        if (IsServer && NetworkManager != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= ClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= ClientDisconnected;
        }
    }

    private void ClientConnected(ulong clientId)
    {
        if (!clientIdToIndex.ContainsKey(clientId))
        {
            clientIdToIndex[clientId] = nextAvailableIndex++;
        }

        Debug.Log("Connected: " + clientId + ", Assigned Index: " + clientIdToIndex[clientId]);

        foreach (var player in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
        {
            if (player.OwnerClientId == clientId)
            {
                player.PlayerId.Value = (ulong)clientIdToIndex[clientId];
                break;
            }
        }

        TakeProfileServerRpc();
    }

    private void ClientDisconnected(ulong clientId)
    {
        if (!clientIdToIndex.ContainsKey(clientId)) return;

        int removedIndex = clientIdToIndex[clientId];
        clientIdToIndex.Remove(clientId);

        // Понижаем индекс у всех, кто был выше вышедшего
        List<ulong> keys = new List<ulong>(clientIdToIndex.Keys);
        foreach (var key in keys)
        {
            if (clientIdToIndex[key] > removedIndex)
            {
                clientIdToIndex[key]--;

                // Обновить ID у PlayerMovement (если игрок всё ещё в сцене)
                foreach (var player in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
                {
                    if (player.OwnerClientId == key)
                    {
                        player.PlayerId.Value = (ulong)clientIdToIndex[key];
                        break;
                    }
                }
            }
        }

        nextAvailableIndex--;

        Debug.Log("Disconnected: " + clientId + ", Freed Index: " + removedIndex);
        TakeProfileServerRpc();
    }

    [ServerRpc]
    public void TakeProfileServerRpc()
    {
        TakeProfileClientRpc();
    }

    [Rpc(SendTo.Everyone)]
    public void TakeProfileClientRpc()
    {
        foreach (GameObject temp_playerInfo in GameObject.FindGameObjectsWithTag("Player Info"))
        {
            Destroy(temp_playerInfo);
        }
        CreateProfileServerRpc(SteamClient.SteamId, SteamClient.Name);
    }

    [Rpc(SendTo.Server)]
    public void CreateProfileServerRpc(ulong id, string name)
    {
        CreateProfileRpc(id, name);
    }

    [Rpc(SendTo.Everyone)]
    public void CreateProfileRpc(ulong id, string name)
    {
        _ = CreateProfileInternalAsync(id, name);
    }

    private async Task CreateProfileInternalAsync(ulong id, string name)
    {
        var parent = GameObject.FindGameObjectWithTag("Main Player Info");
        if (parent == null) return;

        GameObject temp_player_info = Instantiate(prefabInstance);
        temp_player_info.transform.SetParent(parent.transform, false);

        avatarInfo = temp_player_info.transform.Find("avatarInfo").GetComponent<UnityEngine.UI.Image>();
        nameInfo = temp_player_info.transform.Find("nameInfo").GetComponent<TextMeshProUGUI>();
        levelInfo = temp_player_info.transform.Find("levelInfo").GetComponent<TextMeshProUGUI>();

        nameInfo.text = name;
        levelInfo.text = id.ToString();

        OnClickReadyButton();

        if (IsServer) 
        {
            isReady = true;
            UpdateReadyVisualRpc(isReady, 0);
            GameObject ready_Btn = GameObject.FindGameObjectWithTag("ClientReady_Btn");
            if (ready_Btn != null) 
                Destroy(ready_Btn);
        }

        var texture = await TakeAvatarAsync(id);
        if (texture != null)
        {
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f);
            avatarInfo.sprite = sprite;
        }
    }

    [Rpc(SendTo.Everyone)]
    private void UpdateReadyVisualRpc(bool isReadyNow, ulong playerId)
    {
        var readyIndicatorImages = GameObject.FindGameObjectsWithTag("isReady");
        readyIndicatorImages[playerId].GetComponent<UnityEngine.UI.Image>().sprite = isReadyNow ? readySprite : notReadySprite;
    }

    public void OnClickReadyButton()
    {
        ulong playerId = Camera.main.transform.parent.parent.GetComponent<PlayerMovement>().PlayerId.Value;

        isReady = !isReady;

        UpdateReadyVisualRpc(isReady, playerId);
    }

    private async Task<Texture2D> TakeAvatarAsync(ulong id)
    {
        var image = await SteamFriends.GetLargeAvatarAsync(id);
        if (!image.HasValue) return texture2D;

        return MakeTextureFromRGBA(image.Value.Data, image.Value.Width, image.Value.Height);
    }

    private Texture2D MakeTextureFromRGBA(byte[] data, uint uwidth, uint uheight)
    {
        int width = (int)uwidth;
        int height = (int)uheight;

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.LoadRawTextureData(data);
        texture.Apply();
        return texture;
    }
}
