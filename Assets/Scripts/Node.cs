using TMPro;
using UnityEngine;

public class Node 
{
    public Vector2Int Coord;
    public int gCost;
    public int hCost;
    public int fCost;

    public int HeuristicCost;

    public Vector2Int PrevCoord;

    public bool isWall;

    public Node cameFromNode;

    //visuals
    public MeshRenderer meshRenderer;
    public TMP_Text gCostText;
    public TMP_Text hCostText;
    public TMP_Text fCostText;

    public Node() {
        Coord = new Vector2Int();
        gCost = int.MaxValue;
        PrevCoord = new Vector2Int(-1, -1);
    }

    public void CalculateFCost() {
        fCost = gCost + hCost;
    }
}
