using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Mathematics;
using UnityEngine.InputSystem;

public class PathFinding : MonoBehaviour
{

    private const int MOVE_STRAIGHT_COST = 10;
    private const int MOVE_DIAGONAL_COST = 14;

    [Header("PathFinding")]
    //map size
    public int Width = 20;
    public int Height = 20;

    public float wallPercent = 0.2f;

    public Vector2Int StartCoord;
    public Vector2Int EndCoord;

    [Header("Tile")]
    public NodeObject Tile;

    private Node[,] mapGrid; //2D array of nodes representing the map
    private NodeObject[,] tileGrid; //2D array of tile objects representing the visual representation of the map


    //"queue" of seen nodes
    private List<Node> Seen = new List<Node>();

    [Header("Visualization")]
    public bool useDijkstra = true;
    public float stepDelay = 0.02f;

    public Color defaultColor = Color.white;
    public Color wallColor = Color.black;

    public Color startColor = Color.green;
    public Color endColor = Color.red;
    public Color evaluatedColor = Color.yellow;
    public Color pathColor = Color.cyan;
    public Color frontierColor = Color.blue;




    public void SetCost(int x, int y, int cost)
    {
        mapGrid[x, y].gCost = cost;
        SetText(x, y);
    }
    public void SetColor(int x, int y, Color color)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
        {
            return;
        }


        tileGrid[x, y].MeshRenderer.material.color = color;
    }
    public void SetText(int x, int y)
    {
        Node node = mapGrid[x, y];

        if (node.isWall)
        {
            tileGrid[x, y].CostText.text = "";
            return;
        }

        if (useDijkstra)
        {
            tileGrid[x, y].CostText.text = node.gCost == int.MaxValue ? "∞" : node.gCost.ToString();
        }
        else
        {

            tileGrid[x, y].CostText.text = $"<align=flush><size=2>{(node.gCost == int.MaxValue ? "∞" : node.gCost.ToString())} {(node.hCost == int.MaxValue ? "∞" : node.hCost.ToString())}</size></align>\n{(node.fCost == int.MaxValue ? "∞" : node.fCost.ToString())}";
            
        }
    }

    private Node GetLowestCostNode(List<Node> nodes)
    {
        Node lowest = nodes[0];
        for (int i = 1; i < nodes.Count; i++)
        {
            if (nodes[i].gCost < lowest.gCost)
            {
                lowest = nodes[i];
            }
        }
        return lowest;
    }

    Node GetLowestFCostNode(List<Node> nodes)
    {
        Node lowest = nodes[0];
        for (int i = 1; i < nodes.Count; i++)
        {
            if (nodes[i].fCost < lowest.fCost)
            {
                lowest = nodes[i];
            }
        }
        return lowest;
    }
    public void SetDikstra(bool useDijkstra)
    {
        this.useDijkstra = useDijkstra;
    }

    private List<Node> GetNeighbors(Node node)
    {
        List<Node> neighbors = new List<Node>();
        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right,
                                    new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1) };

        foreach (Vector2Int dir in directions)
        {
            int nx = node.Coord.x + dir.x;
            int ny = node.Coord.y + dir.y;

            if (nx >= 0 && nx < Width && ny >= 0 && ny < Height)
            {
                if (mapGrid[nx, ny].isWall)
                {
                    continue;
                }

                //prevent corner cutting
                if(dir.x != 0 && dir.y != 0) //diagonal movement
                {
                    if (mapGrid[node.Coord.x + dir.x, node.Coord.y].isWall || mapGrid[node.Coord.x, node.Coord.y + dir.y].isWall)
                    {
                        continue;
                    }
                }

                neighbors.Add(mapGrid[nx, ny]);
            }
        }

        return neighbors;
    }

    public IEnumerator DijkstraRoutine(Node startNode, Node goalNode)
    {
        ResetGridVisuals();
        Seen.Clear();

        //set start node cost to 0
        SetCost(StartCoord.x, StartCoord.y, 0);
        Seen.Add(startNode);

        SetColor(StartCoord.x, StartCoord.y, startColor);
        SetColor(EndCoord.x, EndCoord.y, endColor);

        while (Seen.Count > 0)
        {
            Node curNode = GetLowestCostNode(Seen);
            Seen.Remove(curNode);

            if (curNode == goalNode)
                break;

            if (curNode != startNode)
            {
                SetColor(curNode.Coord.x, curNode.Coord.y, evaluatedColor);
            }

            foreach (Node neighbor in GetNeighbors(curNode))
            {
                int newCost = curNode.gCost + 1;

                if (newCost < neighbor.gCost)
                {

                    neighbor.gCost = newCost;
                    neighbor.cameFromNode = curNode;
                    SetText(neighbor.Coord.x, neighbor.Coord.y);

                    if (!Seen.Contains(neighbor))
                    {
                        Seen.Add(neighbor);

                        if (neighbor != goalNode)
                            SetColor(neighbor.Coord.x, neighbor.Coord.y, frontierColor);
                    }
                }
            }
            yield return new WaitForSeconds(stepDelay);
        }

        //check if goal is reachable
        if (goalNode.cameFromNode == null)
        {
            
            yield break;
        }

        List<Node> reversedPath = new List<Node>();
        Node pathNode = goalNode;
        while (pathNode != startNode)
        {
            reversedPath.Add(pathNode);
            pathNode = pathNode.cameFromNode;
        }

        reversedPath.Reverse();
        foreach (Node node in reversedPath)
        {
            if (node != startNode && node != goalNode)
                SetColor(node.Coord.x, node.Coord.y, pathColor);
            yield return new WaitForSeconds(stepDelay);
        }
    }
    public IEnumerator AStarRoutine(Node startNode, Node goalNode)
    {

        ResetGridVisuals();

        List<Node> OpenList = new List<Node>() { startNode };
        List<Node> ClosedList = new List<Node>();

        foreach (Node node in mapGrid)
        {
            node.gCost = int.MaxValue;
            node.CalculateFCost();
            node.cameFromNode = null;
            SetText(node.Coord.x, node.Coord.y);
        }
        startNode.gCost = 0;
        startNode.hCost = CalculateDistance(startNode, goalNode);
        startNode.CalculateFCost();

        while (OpenList.Count > 0)
        {
            Node currentNode = GetLowestFCostNode(OpenList);

            if (currentNode == goalNode)
            {
                //reached the end, calculate the path
                List<Node> path = CalculatePath(goalNode);
                foreach (Node node in path)
                {
                    if (node != startNode && node != goalNode)
                    {
                        SetColor(node.Coord.x, node.Coord.y, pathColor);
                    }
                    yield return new WaitForSeconds(stepDelay);
                }


                yield break;
            }
            OpenList.Remove(currentNode);
            ClosedList.Add(currentNode);

            if (currentNode.Coord != startNode.Coord && currentNode.Coord != goalNode.Coord)
                SetColor(currentNode.Coord.x, currentNode.Coord.y, evaluatedColor);


            foreach (Node neighbor in GetNeighbors(currentNode))
            {
                if (ClosedList.Contains(neighbor))
                    continue;

                int tentativeGCost = currentNode.gCost + CalculateDistance(currentNode, neighbor);
                if (tentativeGCost < neighbor.gCost)
                {
                    neighbor.cameFromNode = currentNode;
                    neighbor.gCost = tentativeGCost;
                    neighbor.hCost = CalculateDistance(neighbor, goalNode);
                    neighbor.CalculateFCost();
                    SetText(neighbor.Coord.x, neighbor.Coord.y);



                    if (!OpenList.Contains(neighbor))
                    {
                        OpenList.Add(neighbor);
                        if (neighbor.Coord != startNode.Coord && neighbor.Coord != goalNode.Coord)
                            SetColor(neighbor.Coord.x, neighbor.Coord.y, frontierColor);
                    }
                }
            }
            yield return new WaitForSeconds(stepDelay);
        }
        //out of nodes to explore, no path found

        //turn all nodes to red to indicate failure
        foreach (Node node in ClosedList) 
        {
            if (node.Coord != startNode.Coord && node.Coord != goalNode.Coord)
                SetColor(node.Coord.x, node.Coord.y, Color.red);
        }
        yield break;


    }

    List<Node> CalculatePath(Node goalNode)
    {
        List<Node> path = new List<Node>();
        path.Add(goalNode);
        Node current = goalNode;

        while (current.cameFromNode != null)
        {
            path.Add(current.cameFromNode);
            current = current.cameFromNode;
        }
        path.Reverse();
        return path;
    }

    int CalculateDistance(Node a, Node b)
    {
        int xDist = Mathf.Abs(a.Coord.x - b.Coord.x);
        int yDist = Mathf.Abs(a.Coord.y - b.Coord.y);
        int remaining = Mathf.Abs(xDist - yDist);
        return MOVE_DIAGONAL_COST * Mathf.Min(xDist, yDist) + MOVE_STRAIGHT_COST * remaining;
    }
    public void ClearMap()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                mapGrid[x, y].isWall = false;
                SetColor(x, y, defaultColor);
                SetText(x, y);
            }
        }
        ResetGridVisuals();
    }

    //initialize the map
    public void GenerateMap(int width, int height)
    {
        Width = width;
        Height = height;

        //remove any existing tiles
        if (tileGrid != null)
        {
            foreach (NodeObject tile in tileGrid)
            {
                if (tile != null)
                {
                    Destroy(tile.gameObject);
                }
            }
        }

        Camera.main.orthographicSize = Mathf.Max(width, height) / 2f + 1f;
        Camera.main.transform.position = new Vector3(width / 2f - 0.5f, height / 2f - 0.5f, -10f);

        tileGrid = new NodeObject[width, height];
        mapGrid = new Node[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                // Initialize node data
                Node node = new Node();
                node.Coord.x = x;
                node.Coord.y = y;

                if (UnityEngine.Random.value < wallPercent && 
                    (x != StartCoord.x || y != StartCoord.y) && 
                    (x != EndCoord.x || y != EndCoord.y))
                {
                    node.isWall = true;
                }

                mapGrid[x, y] = node;

                // Create graphical representation
                NodeObject tile = Instantiate(Tile, new Vector3(x, y, 0), Quaternion.identity);
                tileGrid[x, y] = tile;
            }
        }

        ResetGridVisuals();
    }



    private void ResetGridVisuals()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                Node node = mapGrid[x, y];
                node.gCost = int.MaxValue;
                node.hCost = 0;
                node.CalculateFCost();
                node.cameFromNode = null;

                SetColor(x, y, node.isWall ? wallColor : defaultColor);
                SetText(x, y);
            }
        }

        SetColor(StartCoord.x, StartCoord.y, startColor);
        SetColor(EndCoord.x, EndCoord.y, endColor);
    }

    void Start()
    {
        GenerateMap(Width, Height);
    }


    private bool isDrawingWalls;
    //update the text on the tiles to reflect the current cost values
    void Update()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());

        if (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.leftButton.isPressed)
        {
            int x = Mathf.RoundToInt(mousePos.x);
            int y = Mathf.RoundToInt(mousePos.y);


            if (x >= 0 && x < Width && y >= 0 && y < Height &&
                (x != StartCoord.x || y != StartCoord.y) &&
                (x != EndCoord.x || y != EndCoord.y))
            {
                // On initial click, decide if this drag will paint walls or erase them
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    isDrawingWalls = !mapGrid[x, y].isWall;
                }

                // Only update the tile if its state actually changes
                if (mapGrid[x, y].isWall != isDrawingWalls)
                {
                    mapGrid[x, y].isWall = isDrawingWalls;
                    SetColor(x, y, isDrawingWalls ? wallColor : defaultColor);
                    SetText(x, y);
                }
            }
        }

        //rmb to set start
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            StopAllCoroutines();
            int x = Mathf.RoundToInt(mousePos.x);
            int y = Mathf.RoundToInt(mousePos.y);

            if (x >= 0 && x < Width && y >= 0 && y < Height &&
                (x != EndCoord.x || y != EndCoord.y))
            {
                StartCoord = new Vector2Int(x, y);
                ResetGridVisuals();
            }
        }

        //mmb to set end
        if (Mouse.current.middleButton.wasPressedThisFrame)
        {
            StopAllCoroutines();
            int x = Mathf.RoundToInt(mousePos.x);
            int y = Mathf.RoundToInt(mousePos.y);

            if (x >= 0 && x < Width && y >= 0 && y < Height &&
                (x != StartCoord.x || y != StartCoord.y))
            {
                EndCoord = new Vector2Int(x, y);
                ResetGridVisuals();
            }
        }

        //start pathfinding on spacebar press
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            StopAllCoroutines();
            if (useDijkstra)
            {
                StartCoroutine(DijkstraRoutine(mapGrid[StartCoord.x, StartCoord.y], mapGrid[EndCoord.x, EndCoord.y]));
            }
            else
            {
                StartCoroutine(AStarRoutine(mapGrid[StartCoord.x, StartCoord.y], mapGrid[EndCoord.x, EndCoord.y]));
            }
        }

        if(Keyboard.current.rKey.wasPressedThisFrame)
        {
            StopAllCoroutines();
            GenerateMap(Width, Height);
        }
        if(Keyboard.current.cKey.wasPressedThisFrame)
        {
            StopAllCoroutines();
            ClearMap();
        }

    }

}
