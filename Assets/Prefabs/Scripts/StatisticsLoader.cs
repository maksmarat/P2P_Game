using System.IO;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;

public class StatisticsLoader : MonoBehaviour
{
    public TextMeshProUGUI statisticsText;

    private static string filePath => Application.persistentDataPath + "/playerStats_secure.json";

    private static readonly string okak = "wewechat_2025!";

    [System.Serializable]
    private class HashedStatsWrapper
    {
        public string jsonData;
        public string hash;
    }

    private void Start()
    {
        PlayerStatsData psd = LoadStats();

        statisticsText.text =
            "<b>Общая статистика</b>\n" +
            $"Всего урона нанесено: {psd.totalDamageDealt * 10:F0}\n" +
            $"-из них эффектами: {psd.effectDamageDealt * 10:F0}\n" +
            $"Урон по боссам: {psd.damage_to_EnemyBoss * 10:F0}\n" +
            $"Поглощённый урон: {psd.damageAbsorbed * 10:F0}\n" +
            $"Получено урона: {psd.damageTaken * 10:F0}\n" +
            $"Вылечено: {psd.healingDone * 10:F0}\n" +
            $"Пройдено расстояние: {psd.distanceTravelled:F1} м\n" +
            $"Максимальный Уровень игрока: {psd.player_lvl:F0}\n" +
            $"Убито врагов: {psd.enemiesKilled:F0}\n\n" +
            "<b>Урон по типам эффектов</b>\n" +
            $"Взрывы: {psd.damage_from_ExplosionAura * 10:F0}\n" +
            $"Огонь: {psd.damage_from_Fire * 10:F0}\n" +
            $"Яд: {psd.damage_from_Poison * 10:F0}\n" +
            $"Молния: {psd.damage_from_Lightning * 10:F0}";

    }

    public static void SaveStats(PlayerStatsData stats)
    {
        string json = JsonUtility.ToJson(stats);
        string hash = ComputeHash(json);

        var wrapper = new HashedStatsWrapper
        {
            jsonData = json,
            hash = hash
        };

        string wrappedJson = JsonUtility.ToJson(wrapper, true);
        File.WriteAllText(filePath, wrappedJson);
    }

    public static PlayerStatsData LoadStats()
    {
        if (!File.Exists(filePath)) return new PlayerStatsData();

        string raw = File.ReadAllText(filePath);
        var wrapper = JsonUtility.FromJson<HashedStatsWrapper>(raw);

        if (ComputeHash(wrapper.jsonData) != wrapper.hash)
        {
            Debug.LogWarning("Hash mismatch — файл изменён!");
            return new PlayerStatsData(); // или null
        }

        return JsonUtility.FromJson<PlayerStatsData>(wrapper.jsonData);
    }

    private static string ComputeHash(string input)
    {
        using (SHA256 sha = SHA256.Create())
        {
            string playerInput = input + okak;
            byte[] inputBytes = Encoding.UTF8.GetBytes(playerInput);
            byte[] hashBytes = sha.ComputeHash(inputBytes);

            StringBuilder sb = new StringBuilder();
            foreach (var b in hashBytes)
                sb.Append(b.ToString("x2"));

            return sb.ToString();
        }
    }

    public static void AddSessionStats(PlayerStatsData sessionStats)
    {
        PlayerStatsData total = LoadStats();
        total.Add(sessionStats);
        SaveStats(total);
    }
}

