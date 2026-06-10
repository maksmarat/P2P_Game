using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;
using System.Collections;
using Network.Framework;
using UnityEngine.SceneManagement;
using TMPro;

public class ChangeClass : NetworkBehaviour
{
    public Camera cam;

    [SerializeField] private Button[] headButtons;
    [SerializeField] private Button[] bodyButtons;

    [SerializeField] private TMP_Dropdown setGameDifficulty;
    [SerializeField] private Button startGameBtn;
    [SerializeField] private Button m_ReturnHomeBtn;

    private int headIndex = 0;
    private int bodyIndex = 0;

    private Sprite readySprite;

    private void Start()
    {
        StartCoroutine(LateStart());
    }

    private IEnumerator LateStart()
    {
        yield return new WaitForSeconds(0.3f);

        NetworkManager.Singleton.OnClientConnectedCallback += ClientConnected;

        m_ReturnHomeBtn.onClick.AddListener(ReturnHome);
        setGameDifficulty.onValueChanged.AddListener(OnDifficultySelected);

        if (PlayerPrefs.HasKey("GameDifficultyNumber"))
        {
            DifficultyManager.Instance.SelectedDifficulty = (GameDifficulty)PlayerPrefs.GetInt("GameDifficultyNumber");
            setGameDifficulty.value = PlayerPrefs.GetInt("GameDifficultyNumber");
        }

        if (startGameBtn != null)
            startGameBtn.onClick.AddListener(OnStartGameClicked);

        // Назначаем выбор по кнопкам
        for (int i = 0; i < headButtons.Length; i++)
        {
            int index = i;
            headButtons[i].onClick.AddListener(() => SelectHead(index));
        }

        for (int i = 0; i < bodyButtons.Length; i++)
        {
            int index = i;
            bodyButtons[i].onClick.AddListener(() => SelectBody(index));
        }

        var blackScreen = FindAnyObjectByType<BlackScreenOnStart>();
        if (blackScreen != null) StartCoroutine(blackScreen.IsBlackScreen());

        readySprite = FindAnyObjectByType<PlayerInfo>().readySprite;

        cam = Camera.main;
    }

    protected new void OnDestroy()
    {
        m_ReturnHomeBtn.onClick.RemoveAllListeners();
        startGameBtn.onClick.RemoveAllListeners();

        if (NetworkManager != null) 
            NetworkManager.Singleton.OnClientConnectedCallback -= ClientConnected;
    }

    public void OnDifficultySelected(int index)
    {
        PlayerPrefs.SetInt("GameDifficultyNumber", index);
        DifficultyManager.Instance.SelectedDifficulty = (GameDifficulty)index;
    }

    public void ReturnHome()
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

        yield return new WaitForSeconds(0.25f);

        NW_NetworkManager.Instance.RequestDisconnect();
        yield return new WaitForEndOfFrame();
        NetworkManager.Singleton.Shutdown();
        SceneManager.LoadScene(0);
    }

    private IEnumerator ShutdownClientRoutine()
    {
        NW_NetworkManager.Instance.RequestDisconnect();
        yield return new WaitForEndOfFrame();

        NetworkManager.Singleton.Shutdown();

        yield return new WaitForSeconds(0.1f);
        SceneManager.LoadScene(0);
    }

    private void OnStartGameClicked() => StartGameServerRpc();

    [ServerRpc(RequireOwnership = false)]
    private void StartGameServerRpc(ServerRpcParams serverRpcParams = default)
    {
        if (serverRpcParams.Receive.SenderClientId != NetworkManager.Singleton.LocalClientId)
            return;

        foreach (var isReady in GameObject.FindGameObjectsWithTag("isReady"))
        {
            if (isReady.GetComponent<Image>().sprite.name != readySprite.name)
            {
                Debug.Log("Not all players are ready. Game start canceled.");
                return;
            }
        }

        StartCoroutine(OnSceneChange());
    }

    private IEnumerator OnSceneChange()
    {
        OnStartGameClickedRpc();

        yield return new WaitForSeconds(0.5f);
        NW_ServerManager.Instance.StartGame();
    }

    [Rpc(SendTo.Everyone)]
    private void OnStartGameClickedRpc()
    {
        cam.transform.parent.parent.GetComponent<PlayerMovement>().blackScreen.SetActive(true);
        FindAnyObjectByType<GoldChipController>().ApplyGoldChips();
    }

    public void SelectHead(int index)
    {
        headIndex = index;
        FindAnyObjectByType<BuildButtonManager>().SaveBuildData(headIndex, bodyIndex, 0, new());
        cam = Camera.main;
        var player = cam.transform.parent.parent.GetComponent<PlayerMovement>();
        UpdateVisuals(player);
    }

    public void SelectBody(int index)
    {
        bodyIndex = index;
        FindAnyObjectByType<BuildButtonManager>().SaveBuildData(headIndex, bodyIndex, 0, new());
        cam = Camera.main;
        var player = cam.transform.parent.parent.GetComponent<PlayerMovement>();
        UpdateVisuals(player);
    }

    private void UpdateVisuals(PlayerMovement pm)
    {
        ulong id = pm.GetComponent<NetworkObject>().NetworkObjectId;
        PlayerChangeVisualsRpc(id, headIndex, bodyIndex);
    }

    [Rpc(SendTo.Everyone)]
    void PlayerChangeVisualsRpc(ulong id, int headIndex, int bodyIndex)
    {
        foreach (GameObject player in GameObject.FindGameObjectsWithTag("Player"))
        {
            if (player.GetComponent<NetworkObject>().NetworkObjectId == id)
            {
                PlayerMovement pm = player.GetComponent<PlayerMovement>();

                foreach (GameObject obj in pm.classesHead)
                    obj.SetActive(false);
                foreach (GameObject obj in pm.classesBody)
                    obj.SetActive(false);

                foreach (GameObject weaponGroup in pm.GetComponentInChildren<InventoryControl>().WeaponGameObject)
                {
                    for (int i = 0; i < weaponGroup.transform.childCount; i++)
                        weaponGroup.transform.GetChild(i).gameObject.SetActive(false);
                }

                pm.classesHead[headIndex].SetActive(true);
                pm.classesBody[bodyIndex].SetActive(true);

                var weapons = pm.GetComponentInChildren<InventoryControl>().WeaponGameObject;
                if (headIndex < weapons.Length)
                {
                    weapons[headIndex].transform.GetChild(0).gameObject.SetActive(true);
                }

                pm.body = pm.classesBody[bodyIndex].transform;
                pm.head = pm.classesHead[headIndex].transform;

                pm.classNumber = headIndex;
            }
        }
    }

    private void ClientConnected(ulong clientId)
    {
        PlayersClassInfoRpc();
    }

    [Rpc(SendTo.Everyone)]
    void PlayersClassInfoRpc()
    {
        cam = Camera.main;
        var pm = cam.transform.parent.parent.GetComponent<PlayerMovement>();
        PlayerChangeVisualsRpc(pm.NetworkObjectId, headIndex, bodyIndex);
    }
}
