using UnityEngine;
using System.Collections.Generic;
using Stopwatch = System.Diagnostics.Stopwatch; // Explicitly aliases Stopwatch to avoid Debug/Diagnostics collision

public class PathfindingDriver : MonoBehaviour
{
    [Header("References")]
    public GridVoxelizer voxelizer;
    public Transform startMarker;
    public Transform targetMarker;

    [Header("Algorithms")]
    public Dijkstra dijkstra;
    public A_Star aStar;
    public ModifiedJPS3D jps3D;

    [Header("Animation & Visualization Settings")]
    [Tooltip("Delay in seconds between placing path segments. Higher = slower motion.")]
    public float animationStepDelay = 0.05f;

    private PathRunner dijkstraRunner;
    private PathRunner aStarRunner;
    private PathRunner jpsRunner;

    private int totalTrials = 0;
    private int successfulTrials = 0;

    void Start()
    {
<<<<<<< Updated upstream
        if (voxelizer != null)
        {
            voxelizer.CreateGrid();
        }

        dijkstraRunner = CreateRunnerGameObject("Runner_Dijkstra", Color.red, 0.15f, 0.1f);
        aStarRunner = CreateRunnerGameObject("Runner_AStar", Color.green, 0.20f, 0.2f);
        jpsRunner = CreateRunnerGameObject("Runner_JPS3D", Color.cyan, 0.25f, 0.3f);
=======
        dijkstraRunner = CreateRunnerGameObject("Runner_Dijkstra", Color.red, 0.15f, 0.1f);
        aStarRunner = CreateRunnerGameObject("Runner_AStar", Color.green, 0.20f, 0.2f);
        jpsRunner = CreateRunnerGameObject("Runner_JPS3D", Color.cyan, 0.25f, 0.3f);

        // Runs automatically once on startup!
        TriggerMultiPathfinding();
>>>>>>> Stashed changes
    }

    private PathRunner CreateRunnerGameObject(string name, Color color, float width, float yOffset)
    {
        GameObject runnerObject = new GameObject(name);
        runnerObject.transform.parent = this.transform;
        PathRunner runner = runnerObject.AddComponent<PathRunner>();
        runner.SetupPipeline(color, width);
        return runner;
    }

    void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            TriggerMultiPathfinding();
        }
    }

    public void TriggerMultiPathfinding()
    {
        if (voxelizer == null || startMarker == null || targetMarker == null) return;

<<<<<<< Updated upstream
        Node startNode = voxelizer.GetNodeFromWorldPosition(startMarker.position);
        Node targetNode = voxelizer.GetNodeFromWorldPosition(targetMarker.position);

        if (startNode == null || targetNode == null)
        {
            UnityEngine.Debug.LogError("Start or Target marker is out of grid bounds!");
            return;
        }

        // Log a warning instead of forcibly teleporting markers across the map
        if (!startNode.isWalkable || !targetNode.isWalkable)
        {
            UnityEngine.Debug.LogWarning("One of the markers is placed inside or touching a red obstacle box! Pathfinding halted.");
=======
        // 1. Rebuild grid to account for active obstacles
        voxelizer.CreateGrid();

        // 2. ALWAYS randomize marker positions for a new benchmark run
        RepositionMarkersSafely();

        // 3. Get the fresh nodes after moving
        Node startNode = voxelizer.GetNodeFromWorldPosition(startMarker.position);
        Node targetNode = voxelizer.GetNodeFromWorldPosition(targetMarker.position);

        if (startNode == null || targetNode == null || !startNode.isWalkable || !targetNode.isWalkable)
        {
            UnityEngine.Debug.LogWarning("Could not find open space for markers. Try again or reduce obstacle count.");
>>>>>>> Stashed changes
            return;
        }

        totalTrials++;
        // Continue running pathfinding algorithms...

        UnityEngine.Debug.Log($"<color=yellow>=================== MULTI-ALGORITHM BENCHMARK ===================</color>");

        // Execute Dijkstra
        if (dijkstra != null)
        {
            Node[,,] dijkstraGrid = CloneGrid(voxelizer.grid);
            Node dStart = dijkstraGrid[startNode.gridX, startNode.gridY, startNode.gridZ];
            Node dTarget = dijkstraGrid[targetNode.gridX, targetNode.gridY, targetNode.gridZ];

            Stopwatch sw = Stopwatch.StartNew();
            PathResult res = dijkstra.FindPath(dStart, dTarget, dijkstraGrid);
            sw.Stop();

            LogMetrics("Dijkstra (Red)", res, sw.Elapsed.TotalMilliseconds);
            if (res != null && res.Success)
            {
<<<<<<< Updated upstream
                dijkstraRunner.AnimatePath(res.Path, startMarker.position, targetMarker.position, 0.1f, animationStepDelay);
=======
                dijkstraRunner.AnimatePath(res.Path, startMarker.position, targetMarker.position, 0.02f, animationStepDelay);
>>>>>>> Stashed changes
            }
            else dijkstraRunner.ClearPath();
        }

        // Execute A*
        if (aStar != null)
        {
            Node[,,] aStarGrid = CloneGrid(voxelizer.grid);
            Node aStart = aStarGrid[startNode.gridX, startNode.gridY, startNode.gridZ];
            Node aTarget = aStarGrid[targetNode.gridX, targetNode.gridY, targetNode.gridZ];

            Stopwatch sw = Stopwatch.StartNew();
            PathResult res = aStar.FindPath(aStart, aTarget, aStarGrid);
            sw.Stop();

            LogMetrics("A* Search (Green)", res, sw.Elapsed.TotalMilliseconds);
            if (res != null && res.Success)
            {
<<<<<<< Updated upstream
                aStarRunner.AnimatePath(res.Path, startMarker.position, targetMarker.position, 0.2f, animationStepDelay);
=======
                aStarRunner.AnimatePath(res.Path, startMarker.position, targetMarker.position, 0.04f, animationStepDelay);
>>>>>>> Stashed changes
            }
            else aStarRunner.ClearPath();
        }

        // Execute Modified 3D JPS
        if (jps3D != null)
        {
            Node[,,] jpsGrid = CloneGrid(voxelizer.grid);
            Node jStart = jpsGrid[startNode.gridX, startNode.gridY, startNode.gridZ];
            Node jTarget = jpsGrid[targetNode.gridX, targetNode.gridY, targetNode.gridZ];

            Stopwatch sw = Stopwatch.StartNew();
            PathResult res = jps3D.FindPath(jStart, jTarget, jpsGrid);
            sw.Stop();

            LogMetrics("Modified JPS 3D (Cyan)", res, sw.Elapsed.TotalMilliseconds);
            if (res != null && res.Success)
            {
<<<<<<< Updated upstream
                jpsRunner.AnimatePath(res.Path, startMarker.position, targetMarker.position, 0.3f, animationStepDelay);
=======
                jpsRunner.AnimatePath(res.Path, startMarker.position, targetMarker.position, 0.06f, animationStepDelay);
>>>>>>> Stashed changes
            }
            else jpsRunner.ClearPath();
        }
    }

    // Returns a random world position from nodes that are strictly walkable
    public Vector3 GetValidSpawnPosition()
    {
        if (voxelizer == null || voxelizer.grid == null) return Vector3.zero;

        List<Node> validNodes = new List<Node>();
        Node currentStartNode = voxelizer.GetNodeFromWorldPosition(startMarker.position);
        int fixedYLayer = (currentStartNode != null) ? Mathf.Clamp(currentStartNode.gridY, 0, voxelizer.grid.GetLength(1) - 1) : 0;

        int xSize = voxelizer.grid.GetLength(0);
        int zSize = voxelizer.grid.GetLength(2);

        for (int x = 1; x < xSize - 1; x++)
        {
            for (int z = 1; z < zSize - 1; z++)
            {
                Node node = voxelizer.grid[x, fixedYLayer, z];

                // Check if the node AND its immediate 2D neighbors are clear to avoid edge clipping
                if (node != null && node.isWalkable && IsSurroundingAreaClear(x, fixedYLayer, z))
                {
                    validNodes.Add(node);
                }
            }
        }

        if (validNodes.Count == 0)
        {
            UnityEngine.Debug.LogWarning("No buffered walkable nodes found, defaulting to basic walkable node.");
            return startMarker.position;
        }

        return validNodes[Random.Range(0, validNodes.Count)].worldPosition;
    }

    private bool IsSurroundingAreaClear(int gridX, int gridY, int gridZ)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                if (!voxelizer.grid[gridX + dx, gridY, gridZ + dz].isWalkable)
                    return false;
            }
        }
        return true;
    }

    // Call this to reposition markers safely onto valid grid nodes
    public void RepositionMarkersSafely()
    {
        if (startMarker == null || targetMarker == null) return;

        Vector3 newStart = GetValidSpawnPosition();
        Vector3 newTarget = GetValidSpawnPosition();

        // Ensure start and target aren't too close to each other
        int attempts = 0;
        while (Vector3.Distance(newStart, newTarget) < 3.0f && attempts < 100)
        {
            newTarget = GetValidSpawnPosition();
            attempts++;
        }

        startMarker.position = newStart;
        targetMarker.position = newTarget;
    }

    private void LogMetrics(string algoName, PathResult result, double timeMs)
    {
        if (result != null && result.Success)
        {
            float dist = CalculatePathDistance(result.Path);
            UnityEngine.Debug.Log(
                $"[{algoName}] Distance: {dist:F2} | Time: {timeMs:F4} ms | Expanded: {result.NodesExpanded} nodes | Steps: {result.Path.Count}"
            );
        }
        else
        {
            UnityEngine.Debug.LogWarning($"[{algoName}] Pathfinding Failed in {timeMs:F4} ms.");
        }
    }

    private float CalculatePathDistance(List<Node> path)
    {
        if (path == null || path.Count == 0) return 0f;
        float distance = Vector3.Distance(startMarker.position, path[0].worldPosition);
        for (int i = 0; i < path.Count - 1; i++)
        {
            distance += Vector3.Distance(path[i].worldPosition, path[i + 1].worldPosition);
        }
        distance += Vector3.Distance(path[path.Count - 1].worldPosition, targetMarker.position);
        return distance;
    }

    private Node[,,] CloneGrid(Node[,,] source)
    {
        int xSize = source.GetLength(0);
        int ySize = source.GetLength(1);
        int zSize = source.GetLength(2);

        Node[,,] clone = new Node[xSize, ySize, zSize];

        for (int x = 0; x < xSize; x++)
        {
            for (int y = 0; y < ySize; y++)
            {
                for (int z = 0; z < zSize; z++)
                {
                    Node original = source[x, y, z];
                    clone[x, y, z] = new Node(original.isWalkable, original.worldPosition, original.gridX, original.gridY, original.gridZ);
                }
            }
        }
        return clone;
    }
}