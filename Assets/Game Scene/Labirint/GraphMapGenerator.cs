using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System.Collections;
using Unity.Netcode;

public class GraphMapGenerator : NetworkBehaviour
{
    public int RoomCount = 10;
    public int Seed = 0;
    public Vector2Int rangeBetweenRooms = new();

    private Dictionary<Vector2Int, RoomNode> roomGrid = new();
    private List<RoomNode> roomList = new List<RoomNode>();
    private HashSet<Vector2Int> occupiedTiles = new HashSet<Vector2Int>();
    private List<Vector2Int> previousPoints = new();
    public GameObject box;

    public Dictionary<Vector2Int, RoomNode> GenerateMap(int regionId, List<Vector2Int> allowedPositions, Vector2Int startPos, Dictionary<RoomType, List<GameObject>> prefabDict, List<Vector2Int> points)
    {
        occupiedTiles.Clear();
        roomGrid.Clear();
        roomList.Clear();
        previousPoints.Clear();
        previousPoints.AddRange(points);

        UnityEngine.Random.InitState(Seed);

        Vector2Int roomSize;
        RoomType first = RoomType.Start;
        if (startPos == Vector2Int.zero) first = RoomType.Start;
        else first = RoomType.Normal;

        roomSize = GetRoomSize(prefabDict, first);

        int x = 0;

        if (first != RoomType.Start)
        {
            while (!CanPlaceRoom(startPos, roomSize, allowedPositions) && x < 1000)
            {
                x++;
                startPos = allowedPositions[UnityEngine.Random.Range(0, allowedPositions.Count)];
                if (x > 200)
                {
                    roomSize = GetRoomSize(prefabDict, RoomType.Normal);
                }
            }
        }
        else RememberoccupiedTilesRpc(startPos, roomSize);

        RoomNode startRoom = new RoomNode
        {
            GridPosition = startPos,
            Type = first,
            Size = roomSize
        };

        roomGrid[startRoom.GridPosition] = startRoom;
        roomList.Add(startRoom);

        Queue<RoomNode> expansionQueue = new Queue<RoomNode>();
        expansionQueue.Enqueue(startRoom);

        x = 0;
        while (roomList.Count < RoomCount && expansionQueue.Count > 0 && x < 1000)
        {
            x++;
            RoomNode current = expansionQueue.Dequeue();

            List<Direction> directions = Enum.GetValues(typeof(Direction)).Cast<Direction>().OrderBy(d => UnityEngine.Random.value).ToList();

            foreach (var dir in directions)
            {
                RoomType newRoomType = RoomType.Normal;

                if (RoomCount - roomList.Count < 2)
                {
                    newRoomType = RoomType.Transition;
                }

                Vector2Int newRoomSize = GetRoomSize(prefabDict, newRoomType);
                int spacing = GetRandomSpacing();

                // Размер текущей комнаты
                Vector2Int currentSize = current.Size;

                // Смещение от текущей комнаты с учётом размеров и зазора
                Vector2Int offset = DirectionToOffset(dir);
                Vector2Int newPos = current.GridPosition + new Vector2Int(
                    offset.x * (currentSize.x / 2 + newRoomSize.x / 2 + spacing),
                    offset.y * (currentSize.y / 2 + newRoomSize.y / 2 + spacing)
                );

                if (roomGrid.ContainsKey(newPos) || !CanPlaceRoom(newPos, newRoomSize, allowedPositions))
                    continue;

                RoomNode newRoom = new RoomNode
                {
                    GridPosition = newPos,
                    Type = newRoomType,
                    Size = newRoomSize
                };

                roomGrid[newPos] = newRoom;
                roomList.Add(newRoom);
                expansionQueue.Enqueue(newRoom);

                if (roomList.Count >= RoomCount) break;
            }

        }

        AssignSpecialRooms();

        SendToRoomSpawnerRpc(regionId);

        return roomGrid;
    }

    [Rpc(SendTo.Everyone)]
    private void SendToRoomSpawnerRpc(int regionId)
    {
        RoomSpawner rs = FindAnyObjectByType<RoomSpawner>();

        while (rs.groundPoints.Count <= regionId)
        {
            rs.groundPoints.Add(new List<Vector2Int>());
        }
        rs.groundPoints[regionId].AddRange(occupiedTiles);
        //Debug.Log(rs.groundPoints[regionId].Count);
        occupiedTiles.Clear();
    }

    Vector2Int GetRoomSize(Dictionary<RoomType, List<GameObject>> prefabDict, RoomType type)
    {
        int width = 0;
        int height = 0;

        if (prefabDict.TryGetValue(type, out List<GameObject> prefabList))
        {
            int rand = UnityEngine.Random.Range(0, prefabList.Count);
            width = (int)prefabList[rand].transform.localScale.x;
            height = (int)prefabList[rand].transform.localScale.z;
        }
        return new Vector2Int(width, height);
    }

    int GetRandomSpacing()
    {
        return UnityEngine.Random.Range(rangeBetweenRooms.x, rangeBetweenRooms.y); // от 2 до 10 юнитов
    }


    bool CanPlaceRoom(Vector2Int centerPos, Vector2Int size, List<Vector2Int> allowedPositions)
    {
        int halfWidth = size.x / 2;
        int halfHeight = size.y / 2;

        for (int x = -halfWidth; x <= halfWidth; x++)
        {
            for (int y = -halfHeight; y <= halfHeight; y++)
            {
                Vector2Int checkPos = centerPos + new Vector2Int(x, y);
                if (!allowedPositions.Contains(checkPos) || occupiedTiles.Contains(checkPos) || previousPoints.Contains(checkPos))
                    return false;
            }
        }

        RememberoccupiedTilesRpc(centerPos, size);

        return true;
    }

    [Rpc(SendTo.Everyone)]
    private void RememberoccupiedTilesRpc(Vector2Int centerPos, Vector2Int size)
    {
        int halfWidth = size.x / 2;
        int halfHeight = size.y / 2;

        for (int x = -halfWidth; x < halfWidth; x++)
        {
            for (int y = -halfHeight; y < halfHeight; y++)
            {
                Vector2Int tilePos = centerPos + new Vector2Int(x, y);
                occupiedTiles.Add(tilePos);
                ///Vector3 worldPos = new Vector3(tilePos.x + 0.5f, 0.1f, tilePos.y + 0.5f);
                ///Debug.DrawRay(worldPos, Vector3.up * 2f, Color.red, 200f);
            }
        }
    }


    private void AssignSpecialRooms()
    {
        // Магазин — случайная обычная комната
        var shopRoom = roomList.FirstOrDefault(r => r.Type == RoomType.Normal);
        if (shopRoom != null) shopRoom.Type = RoomType.Shop;

        // Можно также добавить секретные комнаты, подключив их только с одной стороны
    }

    private Vector2Int DirectionToOffset(Direction dir)
    {
        return dir switch
        {
            Direction.Up => Vector2Int.up,
            Direction.Down => Vector2Int.down,
            Direction.Left => Vector2Int.left,
            Direction.Right => Vector2Int.right,
            _ => Vector2Int.zero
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

    private int ManhattanDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
}
