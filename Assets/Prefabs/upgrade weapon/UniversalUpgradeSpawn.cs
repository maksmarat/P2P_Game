using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class UniversalUpgradeSpawn : NetworkBehaviour
{
    public enum UpgradeType
    {
        Weapon,
        Disposable,
        Chip,
        Artifact
    }

    public GameObject weaponUpgradePrefab;
    public GameObject disposableUpgradePrefab;
    public GameObject ChipPrefab;
    public GameObject artifactPrefab;

    public ChipData chipdata;

    public int spawnCountOfRegion = 1000;
    public UpgradeType upgradeType;
    private static readonly StatType[] allStats = (StatType[])System.Enum.GetValues(typeof(StatType));
    private List<Vector2Int> validPoint = new();
    private int disposableUpgradeMax;

    public void WaitForSpawn(List<List<Vector2Int>> GroundPoints)
    {
        if (!IsServer) { return; }

        spawnCountOfRegion = (int)(spawnCountOfRegion * DifficultyManager.Instance.GetLootMultiplier());

        disposableUpgradeMax = disposableUpgradePrefab.GetComponent<DisposableUpgrade>().upgradeMaterial.Length + 1;

        for (int c = 0; c < 4; c++)
        {
            upgradeType = (UpgradeType)c;

            for (int region = 0; region < GroundPoints.Count; region++)
            {
                if (c == 3 && region == 0) { region = 1; }

                validPoint.Clear();
                validPoint.AddRange(GroundPoints[region]);

                for (int i = 0; i < spawnCountOfRegion; i++)
                {
                    Vector3 position;
                    bool valid = false;

                    for (int attempts = 0; attempts < 40 && !valid; attempts++)
                    {
                        Vector2Int pos = validPoint[Random.Range(0, validPoint.Count)];
                        position = new Vector3(pos.x + Random.Range(-1f, 1f), -1.42f, pos.y + Random.Range(-1f, 1f));

                        Vector3 halfExtents = upgradeType == UpgradeType.Weapon ? new Vector3(1f, 0.05f, 2f) : new Vector3(1f, 0.05f, 1f);

                        if (!Physics.CheckBox(position, halfExtents))
                        {
                            valid = true;

                            // Спавн
                            switch (upgradeType)
                            {
                                case UpgradeType.Weapon:
                                    SpawnWeaponUpgradeRpc(position, GenerateWeaponUpgrade());
                                    break;
                                case UpgradeType.Disposable:
                                    SpawnDisposableUpgradeRpc(position, GenerateDisposableUpgrade());
                                    break;
                                case UpgradeType.Chip:
                                    var result = RandomizeTemplate(chipdata);
                                    SpawnChipRpc(position, result.type, result.chipTier, result.stats, result.values, 0);
                                    break;
                                case UpgradeType.Artifact:
                                    SpawnArtifactRpc(position);
                                    i = spawnCountOfRegion;
                                    break;
                            }
                        }
                    }
                }
            }
        }

        validPoint.Clear();
        foreach (var list in GroundPoints)
            validPoint.AddRange(list);

        foreach (var point in validPoint)
        {
            //Debug.DrawRay(new Vector3(point.x, 0, point.y), Vector3.up * 10, Color.red, 200f);
        }
    }

    public int[] GenerateWeaponUpgrade()
    {
        int[] upgrade = new int[2];

        var upgradeComponent = weaponUpgradePrefab.GetComponent<UpgradeWeapon>();
        var definitions = upgradeComponent.upgradeWeaponDefinitions;

        var weaponUpgradeMax = definitions.Count;

        // Выбираем случайный апгрейд
        int index = Random.Range(0, weaponUpgradeMax);
        upgrade[0] = definitions[index].upgradeId;

        int levelCount = definitions[index].levels.Count;

        int level = 0;

        if (levelCount == 1)
        {
            level = 0;
        }
        else if (levelCount == 2)
        {
            level = Random.Range(0, 100) < 90 ? 0 : 1;
        }
        else // 3 или более
        {
            int roll = Random.Range(0, 100);
            level = roll switch
            {
                < 60 => 0,
                < 95 => 1,
                _ => 2
            };

            // если больше 3 уровней — clamp к допустимому максимуму
            level = Mathf.Min(level, levelCount - 1);
        }

        upgrade[1] = level;
        return upgrade;
    }

    private int GenerateDisposableUpgrade()
    {
        return Random.Range(1, disposableUpgradeMax); // расширять по мере добавления новых одноразовых способностей
    }

    [Rpc(SendTo.Server)]
    public void SpawnWeaponUpgradeRpc(Vector3 position, int[] upgrade)
    {
        position.y = -1.42f;
        Vector3? validPosition = FindFreePosition(position, new Vector3(1f, 0.05f, 2f), 10f, 0.5f);

        if (validPosition != null)
        {
            GameObject go = Instantiate(weaponUpgradePrefab, validPosition.Value, Quaternion.identity);
            go.transform.Rotate(0, -90, 0);

            var comp = go.GetComponent<UpgradeWeapon>();
            comp.upgradeInfo = upgrade[0];
            comp.upgradeLevel = upgrade[1];

            go.GetComponent<NetworkObject>().Spawn();
        }
    }

    [Rpc(SendTo.Server)]
    public void SpawnDisposableUpgradeRpc(Vector3 position, int upgrade)
    {
        position.y = -1.42f;
        Vector3? validPosition = FindFreePosition(position, new Vector3(1f, 0.05f, 1f), 10f, 0.5f);

        if (validPosition != null)
        {
            GameObject go = Instantiate(disposableUpgradePrefab, validPosition.Value, Quaternion.identity);
            go.transform.Rotate(0, -90, 0);

            var comp = go.GetComponent<DisposableUpgrade>();
            comp.disposableUpgradeInfo = upgrade;

            go.GetComponent<NetworkObject>().Spawn();
        }
    }

    [Rpc(SendTo.Server)]
    public void SpawnChipRpc(Vector3 position, ChipTargetType type, ChipTier chipTier, StatType[] stats, int[] values, int timer)
    {
        position.y = -1.42f;
        Vector3? validPosition = FindFreePosition(position, new Vector3(1f, 0.05f, 1f), 10f, 0.5f);

        if (validPosition != null)
        {
            GameObject go = Instantiate(ChipPrefab, validPosition.Value, Quaternion.identity);
            go.transform.Rotate(0, -90, 0);

            var comp = go.GetComponent<GeneratedChip>();
            comp.targetType = type;
            comp.tier = chipTier;
            comp.stats = stats;
            comp.values = values;
            comp.timerToDestroy = timer;
            go.GetComponent<NetworkObject>().Spawn();
        }
    }

    public (ChipTargetType type, ChipTier chipTier, StatType[] stats, int[] values) RandomizeTemplate(ChipData template, int statCount = 2)
    {
        ChipTargetType type = (ChipTargetType)Random.Range(0, 2);
        ChipTier chipTier = ChipTier.Common;

        StatType[] stats = PickRandomStats(statCount);
        Vector2Int[] ranges = template.valueRanges;
        List<int> values = new();

        for (int i = 0; i < statCount; i++)
        {
            int rand = Random.Range(ranges[(int)stats[i]].x, ranges[(int)stats[i]].y);
            if (i == 1)
            {
                if (values[0] < 0) rand = Mathf.Abs(rand);
                if (values[0] > 0) rand = -Mathf.Abs(rand);
            }
            if (rand == 0) i--;
            else values.Add(rand);
        }

        template.valueRanges = ranges;

        return (type, chipTier, stats, values.ToArray());
    }

    private static StatType[] PickRandomStats(int count)
    {
        StatType[] copy = (StatType[])allStats.Clone();
        System.Random rnd = new System.Random();

        // Shuffle
        for (int i = copy.Length - 1; i > 0; i--)
        {
            int j = rnd.Next(i + 1);
            (copy[i], copy[j]) = (copy[j], copy[i]);
        }

        StatType[] result = new StatType[count];
        for (int i = 0; i < count; i++)
        {
            result[i] = copy[i];
        }
        return result;
    }

    [Rpc(SendTo.Server)]
    public void SpawnArtifactRpc(Vector3 position)
    {
        position.y = -1.84f;
        Vector3? validPosition = FindFreePosition(position, new Vector3(1f, 0.05f, 2f), 10f, 0.5f);

        if (validPosition != null)
        {
            GameObject go = Instantiate(artifactPrefab, validPosition.Value, Quaternion.identity);
            go.transform.Rotate(0, -90, 0);

            go.GetComponent<NetworkObject>().Spawn();
        }
    }

    private Vector3? FindFreePosition(Vector3 center, Vector3 halfExtents, float maxRadius, float step)
    {
        LayerMask checkMask = LayerMask.GetMask("Wall", "Upgrade Weapon", "Disposable Upgrade", "New Weapon", "Start");

        for (float radius = 0; radius <= maxRadius; radius += step)
        {
            for (float x = -radius; x <= radius; x += step)
            {
                for (float z = -radius; z <= radius; z += step)
                {
                    Vector3 testPos = new Vector3(center.x + x, center.y, center.z + z);
                    if (Physics.OverlapBox(testPos, halfExtents, Quaternion.identity, checkMask).Length == 0)
                        if(validPoint.Contains(new Vector2Int((int)(center.x + x), (int)(center.z + z)))) 
                            return testPos;
                }
            }
        }

        return null;
    }
}
