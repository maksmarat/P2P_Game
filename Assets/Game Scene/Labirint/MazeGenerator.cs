using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.Netcode;
using System.Collections;

[System.Serializable]
public class RegionPrefabSet
{
    public Vector2 GridPosition;
    public RegionType Type;
    public Vector2 RegionSize;
    public List<GameObject> Variants;
}

public enum RegionType
{
    Start,
    Normal,
    Boss,
    Dark
}


public class MazeGenerator : NetworkBehaviour
{
    public int mapWidth = 100;
    public int mapHeight = 100;
    public int regionCount = 8;
    public int seed = 12345;

    // ƒл€ хранени€ какой регион у каждой €чейки
    public int[,] regionMap;

    // ÷ентры регионов
    private List<Vector2Int> regionCenters = new List<Vector2Int>();

    // —писок €чеек в каждом регионе
    public Dictionary<int, List<Vector2Int>> regions = new Dictionary<int, List<Vector2Int>>();

    /*private void Awake()
    {
        seed = (int)(System.DateTime.Now.Ticks % int.MaxValue);
        Random.InitState(seed);
        Debug.Log("Random seed: " + seed);
        GenerateRegions();
        DrawDebug();
    }*/

    public override void OnNetworkSpawn()
    {
        if (!IsServer) { return; }

        int seed;

        if (PlayerPrefs.HasKey("SeedInfo"))
        {
            seed = PlayerPrefs.GetInt("SeedInfo");
        }
        else
        {
            seed = (int)(System.DateTime.Now.Ticks % int.MaxValue);
        }
        Random.InitState(seed);
        Debug.Log("Random seed: " + seed);

        GenerateRegions();
        //DrawDebug();
    }

    void GenerateRegions()
    {
        regionMap = new int[mapWidth, mapHeight];
        regionCenters.Clear();

        int gridSize = Mathf.CeilToInt(Mathf.Sqrt(regionCount));
        float cellWidth = mapWidth / (float)gridSize;
        float cellHeight = mapHeight / (float)gridSize;

        int regionIndex = 0;

        // ÷ентр дл€ региона 0 Ч строго в центре карты
        Vector2Int center0 = new Vector2Int(mapWidth / 2, mapHeight / 2);
        regionCenters.Add(center0);
        regions[regionIndex] = new List<Vector2Int>();
        regionIndex++;

        // ќстальные Ч по сетке с небольшим случайным смещением
        for (int gx = 0; gx < gridSize; gx++)
        {
            for (int gy = 0; gy < gridSize; gy++)
            {
                if (regionIndex >= regionCount) break;

                // Ѕазовый центр €чейки
                int baseX = Mathf.RoundToInt((gx + 0.5f) * cellWidth);
                int baseY = Mathf.RoundToInt((gy + 0.5f) * cellHeight);

                // —лучайное смещение в пределах ±5
                int offsetX = Random.Range(-4, 5);
                int offsetY = Random.Range(-4, 5);

                Vector2Int candidate = new Vector2Int(
                    Mathf.Clamp(baseX + offsetX, 0, mapWidth - 1),
                    Mathf.Clamp(baseY + offsetY, 0, mapHeight - 1)
                );

                regionCenters.Add(candidate);
                regions[regionIndex] = new List<Vector2Int>();
                regionIndex++;
            }
        }

        // ≈сли вдруг не хватило центров Ч добиваем
        while (regionCenters.Count < regionCount)
        {
            Vector2Int fallback = new Vector2Int(Random.Range(0, mapWidth), Random.Range(0, mapHeight));
            regionCenters.Add(fallback);
            regions[regionIndex] = new List<Vector2Int>();
            regionIndex++;
        }

        // «аполнение карты по ближайшему центру (Voronoi)
        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                int closestRegion = 0;
                float closestDist = float.MaxValue;

                for (int i = 0; i < regionCenters.Count; i++)
                {
                    float dist = Vector2Int.Distance(new Vector2Int(x, y), regionCenters[i]);
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        closestRegion = i;
                    }
                }

                regionMap[x, y] = closestRegion;
                regions[closestRegion].Add(new Vector2Int(x - mapWidth / 2, y - mapHeight / 2));
            }
        }

        GetComponent<RoomSpawner>().StartGenerate();
    }


    void DrawDebug()
    {
#if UNITY_EDITOR
        foreach (var pair in regions)
        {
            Color color = Random.ColorHSV(0f, 1f, 0.5f, 1f, 0.5f, 1f);
            foreach (var pos in pair.Value)
            {
                Vector3 worldPos = new Vector3(pos.x, 0, pos.y);
                Debug.DrawLine(worldPos, worldPos + Vector3.up * 2f, color, 100f);
            }
        }
#endif
    }
}