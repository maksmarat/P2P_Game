using UnityEngine;
using Unity.Netcode;

public enum GameDifficulty
{
    StoryMode,
    VeryEasy,
    Easy,
    Normal,
    Hard,
    VeryHard,
    Insane,
    Nightmare,
    WTF
}

public class DifficultyManager : NetworkBehaviour
{
    public static DifficultyManager Instance;

    public GameDifficulty SelectedDifficulty = GameDifficulty.Normal;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // сохран€етс€ при смене сцен
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public float GetEnemyHealthMultiplier()
    {
        return SelectedDifficulty switch
        {
            GameDifficulty.StoryMode => 0.2f,
            GameDifficulty.VeryEasy => 0.4f,
            GameDifficulty.Easy => 0.7f,
            GameDifficulty.Normal => 0.75f,
            GameDifficulty.Hard => 1f,
            GameDifficulty.VeryHard => 1.5f,
            GameDifficulty.Insane => 2.0f,
            GameDifficulty.Nightmare => 3.0f,
            GameDifficulty.WTF => 5.0f,
            _ => 1f
        };
    }

    public float GetEnemyDamageMultiplier()
    {
        return SelectedDifficulty switch
        {
            GameDifficulty.StoryMode => 0.1f,
            GameDifficulty.VeryEasy => 0.2f,
            GameDifficulty.Easy => 0.4f,
            GameDifficulty.Normal => 0.7f,
            GameDifficulty.Hard => 1f,
            GameDifficulty.VeryHard => 1.5f,
            GameDifficulty.Insane => 2.0f,
            GameDifficulty.Nightmare => 3.0f,
            GameDifficulty.WTF => 5.0f,
            _ => 1f
        };
    }

    public float GetEnemyExpMultiplier()
    {
        return SelectedDifficulty switch
        {
            GameDifficulty.StoryMode => 5f,
            GameDifficulty.VeryEasy => 4f,
            GameDifficulty.Easy => 3f,
            GameDifficulty.Normal => 1.5f,
            GameDifficulty.Hard => 1f,
            GameDifficulty.VeryHard => 0.6f,
            GameDifficulty.Insane => 0.4f,
            GameDifficulty.Nightmare => 0.2f,
            GameDifficulty.WTF => 0.1f,
            _ => 1f
        };
    }

    public float GetLootDropMultiplier()
    {
        return SelectedDifficulty switch
        {
            GameDifficulty.StoryMode => 8f,
            GameDifficulty.VeryEasy => 7f,
            GameDifficulty.Easy => 6f,
            GameDifficulty.Normal => 4f,
            GameDifficulty.Hard => 3f,
            GameDifficulty.VeryHard => 2f,
            GameDifficulty.Insane => 1f,
            GameDifficulty.Nightmare => 0.5f,
            GameDifficulty.WTF => 0.1f,
            _ => 1f
        };
    }

    public float GetLootMultiplier()
    {
        return SelectedDifficulty switch
        {
            GameDifficulty.StoryMode => 3f,
            GameDifficulty.VeryEasy => 2.6f,
            GameDifficulty.Easy => 1.9f,
            GameDifficulty.Normal => 1.5f,
            GameDifficulty.Hard => 1f,
            GameDifficulty.VeryHard => 0.6f,
            GameDifficulty.Insane => 0.4f,
            GameDifficulty.Nightmare => 0.2f,
            GameDifficulty.WTF => 0.05f,
            _ => 1f
        };
    }

    // ƒобавь сюда другие параметры (врем€, автохил, спавн и т.п.)
}
