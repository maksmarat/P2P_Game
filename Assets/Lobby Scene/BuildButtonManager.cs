using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

[System.Serializable]
public class PlayerBuildData
{
    public int headIndex;
    public int bodyIndex;
    public int weaponIndex;
    public List<int> chipIndices = new();
}

public static class PlayerStats
{
    public static int LastUsedBuild
    {
        get => PlayerPrefs.GetInt("LastUsedBuild", 0);
        set => PlayerPrefs.SetInt("LastUsedBuild", value);
    }

    private const int MaxBuilds = 4; // Максимум билдов, можешь изменить
    public static Dictionary<int, PlayerBuildData> Builds = new Dictionary<int, PlayerBuildData>();

    static PlayerStats()
    {
        LoadBuilds();
    }

    public static void SaveBuild(int index, PlayerBuildData data)
    {
        if (index < 0 || index >= MaxBuilds) return;

        Builds[index] = data;

        string key = $"Build_{index}";
        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(key, json);
        PlayerPrefs.Save();
    }

    public static PlayerBuildData LoadBuild(int index)
    {
        string key = $"Build_{index}";

        if (PlayerPrefs.HasKey(key))
        {
            string json = PlayerPrefs.GetString(key);
            var data = JsonUtility.FromJson<PlayerBuildData>(json);
            return data;
        }

        // Возвращаем билд по умолчанию
        return new PlayerBuildData
        {
            headIndex = 0,
            bodyIndex = 0,
            weaponIndex = 0,
            chipIndices = new()
        };
    }

    public static void LoadBuilds()
    {
        Builds.Clear();
        for (int i = 0; i < MaxBuilds; i++)
        {
            Builds[i] = LoadBuild(i);
        }
    }
}

public class BuildButtonManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Button[] buildButtons;  // Кнопки Build1, Build2 и т.д.
    [SerializeField] private GameObject buildPanel;  // Общая панель для всех билдов

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = Color.yellow;

    private int selectedBuildIndex = -1;
    private bool panelVisible = false;
    private int temp_index = 0;

    public ChangeClass changeclass;

    private void Start()
    {
        for (int i = 0; i < buildButtons.Length; i++)
        {
            int index = i;
            buildButtons[i].onClick.AddListener(() => OnBuildClicked(index));
        }

        // Загрузка последнего выбранного билда
        selectedBuildIndex = PlayerStats.LastUsedBuild;
        if (selectedBuildIndex < 0 || selectedBuildIndex >= buildButtons.Length)
            selectedBuildIndex = 0;

        temp_index = selectedBuildIndex;
        SelectBuild(selectedBuildIndex);
    }

    private void OnBuildClicked(int index)
    {
        temp_index = index;
        if (selectedBuildIndex == index)
        {
            // Повторное нажатие — скрыть панель
            panelVisible = !panelVisible;
            buildPanel.SetActive(panelVisible);
        }
        else
        {
            SelectBuild(index);
        }
    }

    private void SelectBuild(int index)
    {
        selectedBuildIndex = index;
        PlayerStats.LastUsedBuild = index;

        // Подсветка кнопок
        for (int i = 0; i < buildButtons.Length; i++)
        {
            var colors = buildButtons[i].colors;
            colors.normalColor = (i == index) ? selectedColor : normalColor;
            colors.pressedColor = (i == index) ? selectedColor : normalColor;
            colors.highlightedColor = (i == index) ? selectedColor : normalColor;
            colors.selectedColor = (i == index) ? selectedColor : normalColor;
            buildButtons[i].colors = colors;
        }

        // Показываем панель, загружаем билд
        panelVisible = true;
        buildPanel.SetActive(true);

        LoadBuildData(index);
    }

    private void LoadBuildData(int index)
    {
        Debug.Log($"[BuildSelector] Загрузка билда #{index}");

        var build = PlayerStats.Builds[index];
        changeclass.SelectHead(build.headIndex);
        changeclass.SelectBody(build.bodyIndex);
        // ApplyHead(build.headIndex);
        // ApplyBody(build.bodyIndex);
        // ApplyWeapon(build.weaponIndex);
        // ApplyChips(build.chipIndices);
    }

    public void SaveBuildData(int head, int body, int weapon, List<int> chips)
    {
        var newBuild = new PlayerBuildData
        {
            headIndex = head,
            bodyIndex = body,
            weaponIndex = weapon,
            chipIndices = chips
        };

        PlayerStats.SaveBuild(temp_index, newBuild);
        PlayerStats.LastUsedBuild = temp_index;
    }
}
