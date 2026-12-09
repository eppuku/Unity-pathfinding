using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class PathFinding : MonoBehaviour
{

    [Header("PathFinding")]
    //map size
    public int Width = 20;
    public int Height = 20;

    public Vector2Int StartCoord;
    public Vector2Int EndCoord;

    [Header("Tile")]
    public GameObject Tile;

    private Node[,] mapGrid; //2D array of nodes representing the map
    private GameObject[,] tileGrid; //cache tiles text for updating

    private MeshRenderer[,] tileRenderers; //cache tiles renderers for updating colors

    private TMP_Text[,] textGrid;

    //"queue" of seen nodes
    private List<Node> Seen = new List<Node>();

    [Header("Visualization")]
    public float stepDelay = 0.02f;
    public Color startColor = Color.green;
    public Color endColor = Color.red;
    public Color evaluatedColor = Color.yellow;
    public Color pathColor = Color.cyan;
    public Color frontierColor = Color.blue;




    public void SetCost(int x, int y, int cost) {
        mapGrid[x, y].Cost = cost;
    }
    public void SetColor(int x, int y, Color color) {
        tileRenderers[x, y].material.color = color;
    }

    private Node GetLowestCostNode(List<Node> nodes)
    {
        Node lowest = nodes[0];
        for (int i = 1; i < nodes.Count; i++)
        {
            if (nodes[i].Cost < lowest.Cost)
            {
                lowest = nodes[i];
            }
        }
        return lowest;
    }
    private List<Node> GetNeighbors(Node node)
    {
        List<Node> neighbors = new List<Node>();
        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        foreach (Vector2Int dir in directions)
        {
            int nx = node.Coord.x + dir.x;
            int ny = node.Coord.y + dir.y;

            if (nx >= 0 && nx < Width && ny >= 0 && ny < Height)
            {
                neighbors.Add(mapGrid[nx, ny]);
            }
        }

        return neighbors;
    }

    public IEnumerator DijkstraRoutine()
    {
        Dictionary<Node,Node> cameFrom = new Dictionary<Node, Node>();
        Seen.Clear();

        Node startNode = mapGrid[StartCoord.x, StartCoord.y];
        Node goalNode = mapGrid[EndCoord.x, EndCoord.y];

        //set start node cost to 0
        SetCost(StartCoord.x, StartCoord.y, 0);
        Seen.Add(startNode);

        SetColor(StartCoord.x, StartCoord.y, startColor);
        SetColor(EndCoord.x, EndCoord.y, endColor);

        while(Seen.Count > 0) {
            Node curNode = GetLowestCostNode(Seen);
            Seen.Remove(curNode);

            if(curNode == goalNode) 
                break;

            if(curNode != startNode) {
                SetColor(curNode.Coord.x, curNode.Coord.y, evaluatedColor);
            }

            foreach(Node neighbor in GetNeighbors(curNode)) {
                int newCost = curNode.Cost + 1;

                if(newCost < neighbor.Cost) {
                    
                    neighbor.Cost = newCost;
                    cameFrom[neighbor] = curNode;

                    if(!Seen.Contains(neighbor)) {
                        Seen.Add(neighbor);

                        if(neighbor != goalNode)
                            SetColor(neighbor.Coord.x, neighbor.Coord.y, frontierColor);
                    }
                }
            }
            yield return new WaitForSeconds(stepDelay);
        }

        //check if goal is reachable
        if (!cameFrom.ContainsKey(goalNode)) 
            yield break;
        
        List<Node> reversedPath = new List<Node>();
        Node pathNode = goalNode;
        while(pathNode != startNode) {
            reversedPath.Add(pathNode);
            pathNode = cameFrom[pathNode];
        }

        reversedPath.Reverse();
        foreach(Node node in reversedPath) {
            if(node != startNode && node != goalNode)
                SetColor(node.Coord.x, node.Coord.y, pathColor);
            yield return new WaitForSeconds(stepDelay);
        }
        


    }

    //initialize the map
    private void Awake() {
        tileGrid = new GameObject[Width, Height];
        mapGrid = new Node[Width, Height];
        textGrid = new TMP_Text[Width, Height];
        tileRenderers = new MeshRenderer[Width, Height];
        
        //initialize the map grid with new nodes
        for (int x = 0; x < Width; x++) {
            for (int y = 0; y < Height; y++) {
                mapGrid[x, y] = new Node();
                mapGrid[x, y].Coord.x = x;
                mapGrid[x, y].Coord.y = y;  
                              
            }
        }
    }

    void Start()
    {
        //create graphical representation of the map
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                GameObject tile = Instantiate(Tile, new Vector3(mapGrid[x, y].Coord.x, mapGrid[x, y].Coord.y, 0), Quaternion.identity);
                var text = tile.GetComponentInChildren<TMP_Text>();
                text.text = mapGrid[x, y].Cost.ToString();
                tileGrid[x, y] = tile;
                tileRenderers[x, y] = tile.GetComponent<MeshRenderer>();
                textGrid[x, y] = text;
            }
        }

        //run dijkstra
        StartCoroutine(DijkstraRoutine());
    }

    //update the text on the tiles to reflect the current cost values
    void Update()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                if(mapGrid[x, y].Cost == int.MaxValue) {
                    textGrid[x,y].text = "∞";
                } else {
                    textGrid[x,y].text = mapGrid[x, y].Cost.ToString();
                }

            }
        }
    }

}
