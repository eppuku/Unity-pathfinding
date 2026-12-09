using UnityEngine;

public class Node 
{
    public Vector2Int Coord;
    public int Cost;
    public Vector2Int PrevCoord;

    public Node() {
        Coord = new Vector2Int();
        Cost = int.MaxValue;
        PrevCoord = new Vector2Int(-1, -1);
    }
}
