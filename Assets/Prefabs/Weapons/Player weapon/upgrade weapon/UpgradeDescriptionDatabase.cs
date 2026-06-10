using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class UpgradeInfo
{
    public int id;
    public string name;
    public List<string> levels;
}

public class UpgradeDescriptionDatabase : MonoBehaviour
{
    public static UpgradeDescriptionDatabase Instance;

    public List<UpgradeInfo> upgrades;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadUpgradeData();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void LoadUpgradeData()
    {
        TextAsset jsonText = Resources.Load<TextAsset>("bullet_upgrades");
        upgrades = new List<UpgradeInfo>(JsonUtilityWrapper.FromJsonArray<UpgradeInfo>(jsonText.text));
    }

    public string GetUpgradeDescription(int upgradeId, int level)
    {
        var upgrade = upgrades.Find(u => u.id == upgradeId);
        if (upgrade == null) return "Неизвестное улучшение";
        if (level >= upgrade.levels.Count) level = upgrade.levels.Count - 1;
        return upgrade.levels[level];
    }

    public string GetUpgradeName(int upgradeId)
    {
        var upgrade = upgrades.Find(u => u.id == upgradeId);
        return upgrade?.name ?? "Неизвестное улучшение";
    }
}

public static class JsonUtilityWrapper
{
    public static T[] FromJsonArray<T>(string json)
    {
        string newJson = "{\"array\":" + json + "}";
        Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(newJson);
        return wrapper.array;
    }

    [System.Serializable]
    private class Wrapper<T>
    {
        public T[] array;
    }
}
