using System.Collections.Generic;
using UnityEngine;

public enum RoomType
{
    Start,
    Normal,
    Boss,
    Shop,
    Secret,
    Transition
}

public enum Direction
{
    Up,
    Down,
    Left,
    Right
}

public class RoomNode
{
    public Vector2Int GridPosition;
    public RoomType Type;
    public Vector2Int Size;
    public Dictionary<Direction, RoomNode> Neighbors = new();
    public GameObject RoomPrefab; // Можно оставить null до спавна
}
