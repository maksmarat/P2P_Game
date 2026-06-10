using Steamworks;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class StatsManager : NetworkBehaviour
{
    public static StatsManager Instance;

    public GameObject finalStatsPrefab;
    [SerializeField] private GameObject finalStatistics;

    private Texture2D texture2D;
    private Transform parent;

    private bool isActiveFinalStatsPage = true;

    private void Awake()
    {
        Instance = this;
    }

    public void ActiveFinalStatsPage()
    {
        parent.gameObject.SetActive(isActiveFinalStatsPage);
        isActiveFinalStatsPage = !isActiveFinalStatsPage;
    }

    public void ReturnHome()
    {
        var player = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId);
        player.GetComponent<PlayerDeath>().PublicReturnHome();
    }

    public void OnVictory()
    {

    }

    public void OnDefeat()
    {

    }

    public void ShowFinalStats(ulong playerId, float[] stats)
    {
        ShowFinalStatsRpc(playerId, stats, SteamClient.Name, SteamClient.SteamId);
    }

    [Rpc(SendTo.Everyone)]
    public void ShowFinalStatsRpc(ulong playerId, float[] stats, string name, ulong id)
    {
        _ = ShowFinalStatsAsync(playerId, stats, name, id);
    }

    private async Task ShowFinalStatsAsync(ulong playerId, float[] stats, string name, ulong id)
    {
        parent = GameObject.FindGameObjectWithTag("Final Stats Info").transform.GetChild(0);
        if (parent == null) return;

        finalStatistics.SetActive(true);
        parent.parent.gameObject.GetComponent<Image>().enabled = true;
        GameObject temp_final_stats = Instantiate(finalStatsPrefab);
        temp_final_stats.transform.SetParent(parent.transform, false);

        Image avatarInfo = temp_final_stats.transform.Find("avatarInfo").GetComponent<Image>();
        TextMeshProUGUI nameInfo = temp_final_stats.transform.Find("nameInfo").GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI statsText = temp_final_stats.transform.Find("statsInfo").GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI morestatsInfo = temp_final_stats.transform.Find("morestatsInfo").GetComponent<TextMeshProUGUI>();
        
        nameInfo.text = name;

        statsText.text =
        $"Урон: {stats[0] * 10:F0}\n" +
        $"Урон от эффектов: {stats[1] * 10:F0}\n" +
        $"Поглощённый урон: {stats[2] * 10:F0}\n" +
        $"Пройдено: {stats[3]:F1} м\n" +
        $"Полученный урон: {stats[4] * 10:F0}\n" +
        $"Лечение: {stats[5] * 10:F0}\n" +
        $"Уровень игрока: {stats[12]:F0}\n" +
        $"Убийств: {stats[6]:F0}";

        morestatsInfo.text =
        $"Урон по боссу: {stats[11] * 10:F0}\n" +
        $"Урон от взрывов: {stats[7] * 10:F0}\n" +
        $"Урон от огня: {stats[8] * 10:F0}\n" +
        $"Урон от яда: {stats[9] * 10:F0}\n" +
        $"Урон от молнии: {stats[10] * 10:F0}";

        var texture = await TakeAvatarAsync(id);
        if (texture != null)
        {
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f);
            avatarInfo.sprite = sprite;
        }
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
