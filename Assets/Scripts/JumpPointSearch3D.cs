using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public class JumpPointSearch3D : MonoBehaviour
{
    [Header("References")]
    public GridVoxelizer gridSystem;
    public Transform startMarker;
    public Transform targetMarker;

    [Header("Research Metrics")]
    public float executionTimeMs;
    public int nodesEvaluatedCount;

    // Open set for tracking jump points to evaluate
    private List<Node> openSet;
    private HashSet<Node> closedSet;

    // All 26 possible movement directions in a 3D uniform voxel grid
    private static readonly Vector3Int[] Directions3D = new Vector3Int[]
    {
        // 6 Straight / Axial Directions
        new Vector3Int(1,0,0), new Vector3Int(-1,0,0),
        new Vector3Int(0,1,0), new Vector3Int(0,-1,0),
        new Vector3Int(0,0,1), new Vector3Int(0,0,-1),

        // 12 2D Planar Diagonal Directions
        new Vector3Int(1,1,0), new Vector3Int(1,-1,0), new Vector3Int(-1,1,0), new Vector3Int(-1,-1,0),
        new Vector3Int(1,0,1), new Vector3Int(1,0,-1), new Vector3Int(-1,0,1), new Vector3Int(-1,0,-1),
        new Vector3Int(0,1,1), new Vector3Int(0,1,-1), new Vector3Int(0,-1,1), new Vector3Int(0,-1,-1),

        // 8 True 3D Space Diagonal Directions
        new Vector3Int(1,1,1), new Vector3Int(1,1,-1), new Vector3Int(1,-1,1), new Vector3Int(1,-1,-1),
        new Vector3Int(-1,1,1), new Vector3Int(-1,1,-1), new Vector3Int(-1,-1,1), new Vector3Int(-1,-1,-1)
    };

    public void FindPath()
    {
        Stopwatch sw = new Stopwatch();
        sw.Start();
        nodesEvaluatedCount = 0;

        // 1. Convert our randomized marker vectors into matrix nodes
        Node startNode = gridSystem.GetNodeFromWorldPosition(startMarker.position);
        Node targetNode = gridSystem.GetNodeFromWorldPosition(targetMarker.position);

        openSet = new List<Node> { startNode };
        closedSet = new HashSet<Node>();

        // 2. Core JPS Execution Loop
        while (openSet.Count > 0)
        {
            // Find lowest F Cost node in open set (Standard A* sorting)
            Node currentNode = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].fCost < currentNode.fCost || openSet[i].fCost == currentNode.parent?.fCost)
                {
                    if (openSet[i].hCost < currentNode.hCost)
                        currentNode = openSet[i];
                }
            }

            openSet.Remove(currentNode);
            closedSet.Add(currentNode);
            nodesEvaluatedCount++;

            if (currentNode == targetNode)
            {
                sw.Stop();
                executionTimeMs = (float)sw.Elapsed.TotalMilliseconds;
                UnityEngine.Debug.Log($"[3D JPS Success] Time: {executionTimeMs}ms | Nodes Checked: {nodesEvaluatedCount}");

                // Traces the parent link steps backwards to build the optimal path list
                RetracePath(startNode, targetNode);
                return;
            }

            // 3. Identify Successors using JPS pruning rules instead of checking every single neighbor!
            IdentifySuccessors(currentNode, startNode, targetNode);
        }
    }

    // Core loop that fires ray scans down all 26 directions
    private void IdentifySuccessors(Node currentNode, Node startNode, Node targetNode)
    {
        foreach (Vector3Int dir in Directions3D)
        {
            // Scan down the current direction heading
            Node jumpPoint = Jump(currentNode.gridX, currentNode.gridY, currentNode.gridZ, dir.x, dir.y, dir.z, targetNode);

            // If a valid lookahead milestone corner or goal is hit, treat it like an open A* node
            if (jumpPoint != null && !closedSet.Contains(jumpPoint))
            {
                float distance = Vector3.Distance(currentNode.worldPosition, jumpPoint.worldPosition);
                float tentativeGCost = currentNode.gCost + distance;

                if (!openSet.Contains(jumpPoint) || tentativeGCost < jumpPoint.gCost)
                {
                    jumpPoint.gCost = tentativeGCost;
                    jumpPoint.hCost = Vector3.Distance(jumpPoint.worldPosition, targetNode.worldPosition);
                    jumpPoint.parent = currentNode;

                    if (!openSet.Contains(jumpPoint))
                    {
                        openSet.Add(jumpPoint);
                    }
                }
            }
        }
    }

    // Loop-based 3D matrix line-scanner to safely accelerate over empty nodes without crashing
    private Node Jump(int cx, int cy, int cz, int dx, int dy, int dz, Node targetNode)
    {
        // Step forward along the direction vector immediately to avoid checking the starting node
        cx += dx;
        cy += dy;
        cz += dz;

        while (true)
        {
            // 1. Array Matrix Boundary Safety Check
            if (cx < 0 || cx >= gridSystem.gridSizeX ||
                cy < 0 || cy >= gridSystem.gridSizeY ||
                cz < 0 || cz >= gridSystem.gridSizeZ)
                return null;

            Node current = gridSystem.grid[cx, cy, cz];

            // 2. Stop lookahead instantly if we hit an obstacle voxel
            if (!current.isWalkable) return null;

            // 3. Destination Goal Found Milestone
            if (current == targetNode) return current;

            // 4. Straight Wall Corner Check (Forced Neighbors)
            if (dx != 0 && dy == 0 && dz == 0) // Example for X-axis straight scan
            {
                if ((cy + 1 < gridSystem.gridSizeY && !gridSystem.grid[cx, cy + 1, cz].isWalkable) ||
                    (cy - 1 >= 0 && !gridSystem.grid[cx, cy - 1, cz].isWalkable) ||
                    (cz + 1 < gridSystem.gridSizeZ && !gridSystem.grid[cx, cy, cz + 1].isWalkable) ||
                    (cz - 1 >= 0 && !gridSystem.grid[cx, cy, cz - 1].isWalkable))
                {
                    return current;
                }
            }

            // 5. Diagonal Split Evaluation Lookahead Sub-scans
            if (dx != 0 && dz != 0) // 2D Horizontal Diagonal
            {
                if (Jump(cx, cy, cz, dx, 0, 0, targetNode) != null || Jump(cx, cy, cz, 0, 0, dz, targetNode) != null)
                    return current;
            }
            if (dy != 0) // Vertical 3D component scans
            {
                if (Jump(cx, cy, cz, dx, 0, 0, targetNode) != null ||
                    Jump(cx, cy, cz, 0, dy, 0, targetNode) != null ||
                    Jump(cx, cy, cz, 0, 0, dz, targetNode) != null)
                    return current;
            }

            // Move to the next block coordinate along the exact same heading trajectory
            cx += dx;
            cy += dy;
            cz += dz;
        }
    }

    [Header("Visualization")]
    public List<Node> finalCalculatedPath = new List<Node>();

    private void RetracePath(Node startNode, Node endNode)
    {
        List<Node> path = new List<Node>();
        Node currentNode = endNode;

        while (currentNode != startNode)
        {
            path.Add(currentNode);
            currentNode = currentNode.parent;
        }
        path.Add(startNode);
        path.Reverse();

        finalCalculatedPath = path;
    }

    private void OnDrawGizmos()
    {
        if (finalCalculatedPath != null && finalCalculatedPath.Count > 0)
        {
            Gizmos.color = Color.cyan; // Draws a bright cyan line showing your path shortcut!
            for (int i = 0; i < finalCalculatedPath.Count - 1; i++)
            {
                Gizmos.DrawLine(finalCalculatedPath[i].worldPosition, finalCalculatedPath[i + 1].worldPosition);
                Gizmos.DrawSphere(finalCalculatedPath[i].worldPosition, 0.2f); // Draws macro milestone spheres
            }
        }
    }
}