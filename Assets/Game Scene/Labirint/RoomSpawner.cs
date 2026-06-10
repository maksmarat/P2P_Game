using UnityEngine;
using System.Collections.Generic;
using Unity.Netcode;
using System.Collections;
using System.Linq;

[System.Serializable]
public class RoomPrefabSet
{
    public RoomType Type;
    public List<GameObject> Variants; // Несколько вариантов комнат
}

public class RoomSpawner : NetworkBehaviour
{
    [SerializeField] private GameObject planePrefab;

    public List<RoomPrefabSet> RoomPrefabs;

    public int RoomCount = 12;
    public float RoomY = 2;
    public Vector2Int rangeBetweenRooms = new();

    private int Seed;
    private Dictionary<RoomType, List<GameObject>> prefabDict;
    private UniversalUpgradeSpawn uus;
    private EnemySpawn es;

    private MazeGenerator mg;
    public List<List<Vector2Int>> groundPoints = new();
    private List<List<RoomLogic>> allRegions = new();

    public void StartGenerate()
    {
        if (!IsServer) { return; }

        uus = FindAnyObjectByType<UniversalUpgradeSpawn>();
        es = FindAnyObjectByType<EnemySpawn>();

        // Инициализация префабов
        prefabDict = new Dictionary<RoomType, List<GameObject>>();
        mg = GetComponent<MazeGenerator>();
        Seed = mg.seed;

        foreach (var entry in RoomPrefabs)
        {
            prefabDict[entry.Type] = entry.Variants;
        }

        GenerateAndPlaceRooms();
    }

    void AddRoomToRegion(int regionId, RoomLogic logic)
    {
        // Убедимся, что список достаточно длинный
        while (allRegions.Count <= regionId)
        {
            allRegions.Add(new List<RoomLogic>());
        }

        allRegions[regionId].Add(logic);
    }

    private void GenerateAndPlaceRooms()
    {
        GraphMapGenerator generator = GetComponent<GraphMapGenerator>();
        generator.RoomCount = RoomCount;
        generator.Seed = Seed;
        generator.rangeBetweenRooms = rangeBetweenRooms;

        Dictionary<Vector2Int, RoomNode> roomGrid = new();
        Vector2Int startPos = new();

        foreach (var region in mg.regions)
        {
            int regionId = region.Key;
            List<Vector2Int> regionCells = region.Value;

            if (regionId == 0)
            {
                startPos = new Vector2Int(0, 0);
                generator.RoomCount = RoomCount + 1;
            }
            else
            {
                startPos = new Vector2Int(404, 404);
                generator.RoomCount = Random.Range(RoomCount - 1, RoomCount + 1);
            }

            List<Vector2Int> points = new();
            for (int i = 0; i < groundPoints.Count; i++)
            {
                points.AddRange(groundPoints[i]);
            }

            roomGrid = generator.GenerateMap(regionId, regionCells, startPos, prefabDict, points);

            allRegions.Add(new List<RoomLogic>());

            foreach (var kvp in roomGrid)
            {
                Vector2Int gridPos = kvp.Key;
                RoomNode node = kvp.Value;
                // Получаем нужный префаб
                GameObject prefab = null;

                if (prefabDict.TryGetValue(node.Type, out List<GameObject> prefabList))
                {
                    prefab = prefabList[Random.Range(0, prefabList.Count)];
                    foreach (var temp_prefab in prefabList)
                    {
                        if (Mathf.Abs(temp_prefab.transform.localScale.x - node.Size.x) < 0.3f && Mathf.Abs(temp_prefab.transform.localScale.z - node.Size.y) < 0.3f)
                        {
                            prefab = temp_prefab;
                            break;
                        }
                    }
                }

                // Вычисляем мировую позицию
                Vector3 worldPos = new Vector3(
                    gridPos.x,
                    RoomY,
                    gridPos.y
                );

                // Спавн комнаты
                GameObject roomObj = Instantiate(prefab, worldPos, Quaternion.identity, transform);
                roomObj.GetComponent<NetworkObject>().Spawn();
                // (опционально) назначаем в RoomNode ссылку
                node.RoomPrefab = roomObj;

                // (опционально) передаём данные о соседях
                var logic = roomObj.GetComponent<RoomLogic>();
                AddRoomToRegion(regionId, logic);
                if (logic != null)
                {
                    logic.Setup(node); // Передаём все связи, тип и т.п.
                }
                if (node.Type == RoomType.Transition)
                {
                    var portal = roomObj.GetComponent<TransitionPortal>();
                    portal.regionId.Value = regionId;
                }
            }
        }

        CheckRoomNeighbors();
        EndCreateMapRpc();
    }

    [Rpc(SendTo.Everyone)]
    private void EndCreateMapRpc()
    {
        var pph = NetworkUtils.GetPlayerByNetworkId(PlayerMovement.LocalPlayerId).GetComponent<PlayerPortalHud>();
        pph.groundPoints = groundPoints;

        var blackScreen = FindAnyObjectByType<BlackScreenOnStart>();
        if (blackScreen != null) StartCoroutine(blackScreen.IsBlackScreen());
    }

    void CheckRoomNeighbors()
    {
        for (int i = 0; i < allRegions.Count; i++)
        {
            for (int c = 0; c < allRegions[i].Count - 1; c++)
            {
                for (int x = c; x < allRegions[i].Count; x++)
                {
                    CheckRoomNeighborsHelper(allRegions[i][c], allRegions[i][x], i);
                }
            }
        }

        //us.GetComponent<UpgradeSpawn>().WaitForSpawn(groundPoints);
        uus.WaitForSpawn(groundPoints);
        uus.GetComponent<NewWeaponSpawn>().WaitForSpawn(groundPoints);
        es.WaitForSpawn(groundPoints);
        UpdateTilingRpc();
        //FindAnyObjectByType<ChunkedMeshGenerator>().ReplaceAllFloorMeshes();

        for (int i = 0; i < allRegions.Count; i++)
        {
            for (int c = 0; c < allRegions[i].Count; c++)
            {
                allRegions[i][c].NeighboorsCheck();
            }
        }
    }

    private bool CheckRoomNeighborsHelper(RoomLogic room1, RoomLogic room2, int regionId)
    {
        bool isDone = false;

        float threshold = 0.2f;
        Vector3 pos1 = room1.transform.position;
        Vector3 pos2 = room2.transform.position;
        float Width = room1.transform.localScale.x / 2 + room2.transform.localScale.x / 2;
        float Height = room1.transform.localScale.z / 2 + room2.transform.localScale.z / 2;

        Vector3 delta = pos2 - pos1;

        // По оси X (лево/право)
        if (Mathf.Abs(delta.x - Width) < Mathf.Abs(delta.x + Width) && Mathf.Abs(delta.z) < threshold)
        {
            isDone = CreateDoorPlaneBetweenRooms(room1, room2, Direction.Left, regionId);
        }
        else if (Mathf.Abs(delta.x + Width) < Mathf.Abs(delta.x - Width) && Mathf.Abs(delta.z) < threshold)
        {
            isDone = CreateDoorPlaneBetweenRooms(room1, room2, Direction.Right, regionId);
        }
        // По оси Z (вверх/вниз)
        if (Mathf.Abs(delta.z - Height) < Mathf.Abs(delta.z + Height) && Mathf.Abs(delta.x) < threshold)
        {
            isDone = CreateDoorPlaneBetweenRooms(room1, room2, Direction.Up, regionId);
        }
        else if (Mathf.Abs(delta.z + Height) < Mathf.Abs(delta.z - Height) && Mathf.Abs(delta.x) < threshold)
        {
            isDone = CreateDoorPlaneBetweenRooms(room1, room2, Direction.Down, regionId);
        }

        return isDone;
    }

    private bool CreateDoorPlaneBetweenRooms(RoomLogic room1, RoomLogic room2, Direction dir, int regionId)
    {
        GameObject door1 = room1.doors[(int)dir];
        GameObject door2 = room2.doors[(int)Opposite(dir)];

        Vector3 direction = DirectionToOffset(dir).normalized;
        Vector3 center = (door1.transform.position + door2.transform.position) / 2f;
        int distance = (int)Vector3.Distance(door1.transform.position, door2.transform.position);

        Ray rayForward = new Ray(center, direction);
        Ray rayBackward = new Ray(center, -direction);

        if (IsRoomBetweenDoors(door1.transform.position, door2.transform.position, distance))
        {
            return false;
        }

        bool hitForward = Physics.Raycast(rayForward, out RaycastHit hit1, distance, LayerMask.GetMask("Door", "Wall"));
        bool hitBackward = Physics.Raycast(rayBackward, out RaycastHit hit2, distance, LayerMask.GetMask("Door", "Wall"));

        if (!hitForward || !hitBackward)
        {
            return false;
        }

        Vector3 start = hit2.point; // в сторону Opposite
        Vector3 end = hit1.point;   // в сторону dir

        Vector3 finalCenter = (start + end) / 2f;
        Vector3 finalDirection = (end - start).normalized;
        float length = Vector3.Distance(start, end);

        ///Debug.DrawLine(start, end, Color.cyan, 5f);
        ///Debug.DrawRay(center, direction, Color.green, 5f);
        ///Debug.DrawRay(center, -direction, Color.red, 5f);

        room1.Neighbors[dir] = true;
        room2.Neighbors[Opposite(dir)] = true;

        CreateDoorPlaneBetweenRoomsRpc(finalCenter, finalDirection, length);

        return true;
    }

    private bool IsRoomBetweenDoors(Vector3 door1Pos, Vector3 door2Pos, int steps = 10)
    {
        for (int i = 2; i <= steps - 2; i++)
        {
            float t = i / (float)steps;
            Vector3 point = Vector3.Lerp(door1Pos, door2Pos, t);
            Vector3 rayStart = point + Vector3.up * 2f; // Поднимаемся чуть выше
            Ray rayDown = new Ray(rayStart, Vector3.down);

            if (Physics.Raycast(rayDown, out RaycastHit hit, 10f, LayerMask.GetMask("Ground")))
            {
                //Debug.DrawRay(rayStart, Vector3.down * hit.distance, Color.red, 2f);
                return true;
            }

            //Debug.DrawRay(rayStart, Vector3.down * 10f, Color.green, 2f);
        }

        return false;
    }

    [Rpc(SendTo.Everyone)]
    private void CreateDoorPlaneBetweenRoomsRpc(Vector3 center, Vector3 direction, float length)
    {
        GameObject plane = Instantiate(planePrefab);
        
        plane.transform.position = center;
        plane.transform.forward = direction;
        plane.transform.Rotate(0, 0, 90);
        plane.transform.localScale = new Vector3(2, 2.805f, length); // Настроить по ширине двери
    }

    /*IEnumerator ConnectRegions(List<List<RoomLogic>> allRegions)
    {
        yield return null;

        int totalRegions = allRegions.Count;
        HashSet<(int, int)> connectedPairs = new(); // чтобы не соединять одну и ту же пару дважды

        for (int i = 0; i < totalRegions; i++)
        {
            for (int j = i + 1; j < totalRegions; j++)
            {
                if (connectedPairs.Contains((i, j)) || connectedPairs.Contains((j, i)))
                    continue;

                List<(RoomLogic roomA, RoomLogic roomB, float dist)> candidates = new();

                foreach (var roomA in allRegions[i])
                {
                    foreach (var roomB in allRegions[j])
                    {
                        float dist = Vector3.Distance(roomA.transform.position, roomB.transform.position);
                        candidates.Add((roomA, roomB, dist));
                    }
                }

                candidates.Sort((a, b) => a.dist.CompareTo(b.dist));

                foreach (var (roomA, roomB, dist) in candidates)
                {
                    yield return null;
                    if (CreateRoomBetweenRooms(roomA, roomB, i))
                    {
                        connectedPairs.Add((i, j));
                        break;
                    }
                }
            }

            
        }

        Debug.Log($"Объединено регионов: {connectedPairs.Count}");


    }

    private bool CreateRoomBetweenRooms(RoomLogic room1, RoomLogic room2, int regionId)
    {
        bool isDone = true;

        GameObject prefab = null;

        if (prefabDict.TryGetValue(RoomType.Transition, out List<GameObject> prefabList))
        {
            prefab = prefabList[Random.Range(0, prefabList.Count)];
        }

        Vector3 pos = new Vector3(room1.transform.position.x, RoomY, room2.transform.position.z);

        if (Physics.OverlapBox(pos, prefab.transform.localScale + Vector3.up * 4, Quaternion.identity, LayerMask.GetMask("Wall", "Ground")).Length != 0)
        {
            pos = new Vector3(room2.transform.position.x, RoomY, room1.transform.position.z);
            if (Physics.OverlapBox(pos, prefab.transform.localScale + Vector3.up * 4, Quaternion.identity, LayerMask.GetMask("Wall", "Ground")).Length != 0) { return false; }
        }

        GameObject roomObj = Instantiate(prefab, pos, Quaternion.identity, transform);
        roomObj.GetComponent<NetworkObject>().Spawn();

        var logic = roomObj.GetComponent<RoomLogic>();

        logic.GridPosition = new Vector2Int((int)pos.x, (int)pos.z);
        logic.Type = RoomType.Transition;

        bool first = CheckRoomNeighborsHelper(logic, room1, regionId);
        bool second = CheckRoomNeighborsHelper(logic, room2, regionId);

        if (first == false && second == false)
        {
            isDone = false;
            roomObj.GetComponent<NetworkObject>().Despawn();
            return isDone;
        }

        RememberoccupiedTiles(new Vector2Int((int)pos.x, (int)pos.z), new Vector2Int((int)prefab.transform.localScale.x, (int)prefab.transform.localScale.z), regionId);
        allRegions[regionId].Add(logic);

        //if (first == false || second == false) return false;
        return true;
    }

    private void RememberoccupiedTiles(Vector2Int centerPos, Vector2Int size, int regionId)
    {
        int halfWidth = size.x / 2;
        int halfHeight = size.y / 2;

        for (int x = -halfWidth; x < halfWidth; x++)
        {
            for (int y = -halfHeight; y < halfHeight; y++)
            {
                Vector2Int tilePos = centerPos + new Vector2Int(x, y);
                groundPoints[regionId].Add(tilePos);
                //Vector3 worldPos = new Vector3(tilePos.x + 0.5f, 0.1f, tilePos.y + 0.5f);
                //Debug.DrawRay(worldPos, Vector3.up * 2f, Color.red, 200f);
            }
        }
    }*/

    private Vector3 DirectionToOffset(Direction dir)
    {
        return dir switch
        {
            Direction.Up => Vector3.forward,
            Direction.Down => Vector3.back,
            Direction.Left => Vector3.left,
            Direction.Right => Vector3.right,
            _ => Vector3.zero
        };
    }

    private Direction Opposite(Direction dir)
    {
        return dir switch
        {
            Direction.Up => Direction.Down,
            Direction.Down => Direction.Up,
            Direction.Left => Direction.Right,
            Direction.Right => Direction.Left,
            _ => dir
        };
    }

    [Rpc(SendTo.Everyone)]
    private void UpdateTilingRpc()
    {
        foreach (var floor in GameObject.FindGameObjectsWithTag("floor"))
        {
            Vector2 tilingMultiplier = new Vector2(5, 5);

            MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
            if (renderer == null || renderer.sharedMaterial == null)
                continue;

            // Создаём копию материала, если это ещё не сделано
            Material mat = renderer.material;

            Vector3 scale = floor.transform.lossyScale;
            Vector2 newTiling = new Vector2(scale.x * tilingMultiplier.x, scale.z * tilingMultiplier.y);

            if (mat.HasProperty("_MainTex"))
                mat.mainTextureScale = newTiling;

            if (mat.HasProperty("_DetailAlbedoMap"))
                mat.SetTextureScale("_DetailAlbedoMap", newTiling);
        }
    }

}
