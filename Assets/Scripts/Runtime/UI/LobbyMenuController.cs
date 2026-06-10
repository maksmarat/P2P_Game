using Network.Framework;
using UnityEngine;
using UnityEngine.UI;
using Steamworks;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

namespace Multiplayer.Runtime.UI
{
    [AddComponentMenu("Network/UI/UI Lobby Menu"), DisallowMultipleComponent]
    public class LobbyMenuController : MonoBehaviour
    {
        [Header("References")]
      //  [SerializeField] private Button m_MapBtn;
     //   [SerializeField] private Button m_ModeBtn;
     //   [SerializeField] private Button m_SettingsBtn;
        [SerializeField] private Button m_CopyLinkBtn;
        [SerializeField] private Button m_StartGameBtn;
        [SerializeField] private TMP_Dropdown setGameDifficulty;
        [SerializeField] private TMP_InputField SeedField;
        //    [Header("Members")]
        //    [SerializeField] private Transform m_MemberRect;
        //    [SerializeField] private UIMember m_MemberPrfeab;

        private void Start()
        {
            PlayerPrefs.DeleteKey("SeedInfo");

            m_CopyLinkBtn.onClick.AddListener(CopyLink);
            //m_StartGameBtn.onClick.AddListener(OnStartGameClicked);
            SeedField.onEndEdit.AddListener(OnSeedEntered);

            NW_NetworkManager.OnConnectionCompleted += OnConnectionCompleted;
            NW_NetworkManager.OnMemberDataChangedEvent += OnMemberDataChanged;
            NW_NetworkManager.OnMemberJoinedEvent += OnMemberJoined;
            NW_NetworkManager.OnMemberLeftEvent += OnMemberLeft;
            NW_NetworkManager.OnMemberKickedEvent += OnMemberKicked;
            NW_NetworkManager.OnMemberBannedEvent += OnMemberBanned;
        }

        private void OnEnable() => RefreshUI();

        private void OnDestroy()
        {
            m_CopyLinkBtn.onClick.RemoveAllListeners();
            m_StartGameBtn.onClick.RemoveAllListeners();
            SeedField.onEndEdit.RemoveAllListeners();

            NW_NetworkManager.OnConnectionCompleted -= OnConnectionCompleted;
            NW_NetworkManager.OnMemberDataChangedEvent -= OnMemberDataChanged;
            NW_NetworkManager.OnMemberJoinedEvent -= OnMemberJoined;
            NW_NetworkManager.OnMemberLeftEvent -= OnMemberLeft;
            NW_NetworkManager.OnMemberKickedEvent -= OnMemberKicked;
            NW_NetworkManager.OnMemberBannedEvent -= OnMemberBanned;
        }

        private void OnSeedEntered(string input)
        {
            if (int.TryParse(input, out int result))
            {
                PlayerPrefs.SetInt("SeedInfo", result);
            }
            else
            {
                PlayerPrefs.DeleteKey("SeedInfo");
            }
        }

        //private void OnStartGameClicked() => StartGameServerRpc();

        /*[ServerRpc(RequireOwnership = false)]
        private void StartGameServerRpc(ServerRpcParams serverRpcParams = default)
        {
            if (serverRpcParams.Receive.SenderClientId != NetworkManager.Singleton.LocalClientId)
                return;

            ///TODO: Check if everybody is ready!
            StartCoroutine(OnSceneChange());
        }

        private IEnumerator OnSceneChange()
        {
            yield return new WaitForSeconds(0.5f);
            NW_ServerManager.Instance.StartGame();
        }*/

        private void RefreshUI()
        {
            var isActive = NetworkManager.Singleton.IsServer;

        //    m_MapBtn.gameObject.SetActive(isActive);
        //    m_ModeBtn.gameObject.SetActive(isActive);
        //    m_SettingsBtn.gameObject.SetActive(isActive);
            m_StartGameBtn.gameObject.SetActive(isActive);
            m_CopyLinkBtn.gameObject.SetActive(isActive);
            SeedField.gameObject.SetActive(isActive);
            setGameDifficulty.gameObject.SetActive(isActive);

            var lobby = NW_NetworkManager.Instance.CurrentLobby;

            if (!lobby.HasValue)
                return;

            /*for (var i = 0; i < m_MemberRect.childCount; i++)
                Destroy(m_MemberRect.GetChild(i).gameObject); // Delete old members!*/

            if (lobby.Value.Members == null || lobby.Value.MemberCount == 0)
                return;

            /*foreach (var member in lobby.Value.Members)
                CreateUIMember(member); // Spawn new members!*/

            /*void CreateUIMember(Friend friend)
            {
                var member = Instantiate(m_MemberPrfeab, m_MemberRect);
                member.Init(friend);
            }*/
        }

        private void CopyLink()
        {
            var lobby = NW_NetworkManager.Instance.CurrentLobby;

            if (lobby.HasValue)
            {
                GUIUtility.systemCopyBuffer = NW_SteamExtensions.GetShareableLink(lobby.Value);
            }
        }

        private void OnConnectionCompleted(NW_NetworkExtensions.ConnectStatus status) => RefreshUI();

        #region Steam Callbacks

        private void OnMemberJoined(Friend friend) => RefreshUI();

        private void OnMemberDataChanged(Friend friend) => RefreshUI();

        private void OnMemberLeft(Friend friend) => RefreshUI();

        private void OnMemberKicked(Friend friend, Friend user) => RefreshUI();

        private void OnMemberBanned(Friend friend, Friend user) => RefreshUI();

        #endregion
    }
}
