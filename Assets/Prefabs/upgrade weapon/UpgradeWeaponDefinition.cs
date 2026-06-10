using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class UpgradeLevelData
{
    public Material material;
    public Sprite sprite;
}

[CreateAssetMenu(fileName = "New Upgrade", menuName = "Upgrade/Weapon Upgrade")]
public class UpgradeWeaponDefinition : ScriptableObject
{
    public int upgradeId; // Соответствует upgradeInfo
    public List<UpgradeLevelData> levels = new();
}

