using UnityEngine;

public enum ChipTargetType
{
    Character,
    Weapon
}

public enum ChipTier
{
    Common,
    Gold
}

public enum StatType
{
    Health,
    Damage,
    Speed,
    Armor,
    BulletSpeed,
    CritChance,
    ShieldVampirism,
    FireRate
}

[System.Serializable]
public struct StatModifier
{
    public StatType stat;
    public int value; // ћожет быть и отрицательное значение
}

[CreateAssetMenu(fileName = "NewChip", menuName = "Chips/Chip")]
public class ChipData : ScriptableObject
{
    public string chipName;
    public ChipTargetType targetType;
    public ChipTier tier;

    public StatType[] possibleStats;
    public Vector2Int[] valueRanges; // X = min, Y = max
    public Sprite icon;

    [Range(1, 3)]
    public int numberOfStats = 2;
}