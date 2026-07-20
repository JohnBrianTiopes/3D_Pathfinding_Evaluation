using System;
using System.Collections.Generic;
using UnityEngine;

public class ModifiedJPS3D : MonoBehaviour, IPathfinder
{
    private static readonly Vector3Int[] Directions26;

    static ModifiedJPS3D()
    {
        // Pre-calculate ONLY the 8 flat 2D horizontal directions (Y is locked to 0)
        List<Vector3Int> dirs = new List<Vector3Int>
    {
        new Vector3Int(1, 0, 0),   // East
        new Vector3Int(-1, 0, 0),  // West
        new Vector3Int(0, 0, 1),   // North
        new Vector3Int(0, 0, -1),  // South
        new Vector3Int(1, 0, 1),   // North-East
        new Vector3Int(-1, 0, 1),  // North-West
        new Vector3Int(1, 0, -1),  // South-East
        new Vector3Int(-1, 0, -1)  // South-West
    };
        Directions26 = dirs.ToArray();
    }

    // Matches your driver's exact interface call framework
    public PathResult FindPath(Node startNode, Node targetNode, Node[,,] grid)
    {
        if (startNode == null || targetNode == null || grid == null)
            return new PathResult(null, 0);

        if (!startNode.isWalkable || !targetNode.isWalkable)
            return new PathResult(null, 0);

        // Reset grid variables (clearing previous run costs)
        ResetGridCosts(grid);

        List<Node> openSet = new List<Node>();
        HashSet<Node> closedSet = new HashSet<Node>();

        int nodesExpanded = 0; // Metric [2.3] Tracker

        startNode.gCost = 0;
        startNode.hCost = GetEuclideanDistance(startNode, targetNode);
        openSet.Add(startNode);

        while (openSet.Count > 0)
        {
            // Pick lowest fCost
            Node currentNode = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].fCost < currentNode.fCost ||
                   (openSet[i].fCost == currentNode.fCost && openSet[i].hCost < currentNode.hCost))
                {
                    currentNode = openSet[i];
                }
            }

            openSet.Remove(currentNode);
            closedSet.Add(currentNode);
            nodesExpanded++; // Each popped node is an expansion

            if (currentNode == targetNode)
            {
                List<Node> finalPath = RetracePath(startNode, targetNode);
                return new PathResult(finalPath, nodesExpanded);
            }

            foreach (Vector3Int direction in Directions26)
            {
                Vector3Int currentGridCoords = new Vector3Int(currentNode.gridX, currentNode.gridY, currentNode.gridZ);
                Node jumpPoint = Jump(currentGridCoords, direction, targetNode, grid);

                if (jumpPoint != null && !closedSet.Contains(jumpPoint))
                {
                    float stepCost = GetStepCost(currentGridCoords, new Vector3Int(jumpPoint.gridX, jumpPoint.gridY, jumpPoint.gridZ));
                    float tentativeGCost = currentNode.gCost + stepCost;

                    if (tentativeGCost < jumpPoint.gCost || !openSet.Contains(jumpPoint))
                    {
                        jumpPoint.gCost = tentativeGCost;
                        jumpPoint.hCost = GetEuclideanDistance(jumpPoint, targetNode);
                        jumpPoint.parent = currentNode;

                        if (!openSet.Contains(jumpPoint))
                        {
                            openSet.Add(jumpPoint);
                        }
                    }
                }
            }
        }

        return new PathResult(null, nodesExpanded); // Failed
    }

    private Node Jump(Vector3Int currentPos, Vector3Int direction, Node targetNode, Node[,,] grid)
    {
        Vector3Int nextPos = currentPos + direction;

        // Out of bounds or obstacle -> terminate search along this line
        if (!IsValid(nextPos, grid) || !GetNode(nextPos, grid).isWalkable)
            return null;

        Node nextNode = GetNode(nextPos, grid);

        // Rule 1: Found the target
        if (nextNode == targetNode)
            return nextNode;

        // Rule 2: Found a forced neighbor along this direction
        if (HasForcedNeighbor(nextPos, direction, grid))
            return nextNode;

        // Rule 3: Diagonal component sweeps (Crucial for 3D JPS!)
        int dx = direction.x;
        int dy = direction.y;
        int dz = direction.z;

        // Case A: Tri-Diagonal Sweep [1, 1, 1]
        if (dx != 0 && dy != 0 && dz != 0)
        {
            // Sweep 1D component axes
            if (Jump(nextPos, new Vector3Int(dx, 0, 0), targetNode, grid) != null ||
                Jump(nextPos, new Vector3Int(0, dy, 0), targetNode, grid) != null ||
                Jump(nextPos, new Vector3Int(0, 0, dz), targetNode, grid) != null)
            {
                return nextNode;
            }
            // Sweep 2D planar diagonal components
            if (Jump(nextPos, new Vector3Int(dx, dy, 0), targetNode, grid) != null ||
                Jump(nextPos, new Vector3Int(dx, 0, dz), targetNode, grid) != null ||
                Jump(nextPos, new Vector3Int(0, dy, dz), targetNode, grid) != null)
            {
                return nextNode;
            }
        }
        // Case B: Planar Diagonal Sweep [1, 1, 0]
        else if ((dx != 0 && dy != 0) || (dx != 0 && dz != 0) || (dy != 0 && dz != 0))
        {
            // Extract the two active non-zero directions
            Vector3Int component1 = (dx != 0) ? new Vector3Int(dx, 0, 0) : new Vector3Int(0, dy, 0);
            Vector3Int component2 = (dz != 0) ? new Vector3Int(0, 0, dz) : new Vector3Int(0, dy, 0);
            if (dx != 0 && dz != 0) component2 = new Vector3Int(0, 0, dz);

            // Sweep both 1D component axes
            if (Jump(nextPos, component1, targetNode, grid) != null ||
                Jump(nextPos, component2, targetNode, grid) != null)
            {
                return nextNode;
            }
        }

        // Continue jumping forward in the same direction
        return Jump(nextPos, direction, targetNode, grid);
    }

    private bool HasForcedNeighbor(Vector3Int pos, Vector3Int dir, Node[,,] grid)
    {
        foreach (Vector3Int checkOffset in Directions26)
        {
            if (Vector3.Dot((Vector3)dir, (Vector3)checkOffset) >= 0.9f) continue;

            Vector3Int neighborPos = pos + checkOffset;
            Vector3Int sideObstaclePos = pos - dir + checkOffset;

            if (IsValid(neighborPos, grid) && IsValid(sideObstaclePos, grid))
            {
                if (!GetNode(sideObstaclePos, grid).isWalkable && GetNode(neighborPos, grid).isWalkable)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private float GetStepCost(Vector3Int p, Vector3Int s)
    {
        int dx = Mathf.Abs(s.x - p.x);
        int dy = Mathf.Abs(s.y - p.y);
        int dz = Mathf.Abs(s.z - p.z);
        return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    private float GetEuclideanDistance(Node a, Node b)
    {
        return Vector3.Distance(new Vector3(a.gridX, a.gridY, a.gridZ), new Vector3(b.gridX, b.gridY, b.gridZ));
    }

    private bool IsValid(Vector3Int pos, Node[,,] grid)
    {
        return pos.x >= 0 && pos.x < grid.GetLength(0) &&
               pos.y >= 0 && pos.y < grid.GetLength(1) &&
               pos.z >= 0 && pos.z < grid.GetLength(2);
    }

    private Node GetNode(Vector3Int pos, Node[,,] grid)
    {
        if (!IsValid(pos, grid)) return null;
        return grid[pos.x, pos.y, pos.z];
    }

    private void ResetGridCosts(Node[,,] grid)
    {
        foreach (Node node in grid)
        {
            if (node != null)
            {
                node.gCost = float.MaxValue; // Reset costs for clean run
                node.hCost = 0;
                node.parent = null;
            }
        }
    }

    private List<Node> RetracePath(Node startNode, Node endNode)
    {
        List<Node> path = new List<Node>();
        Node currentNode = endNode;

        while (currentNode != startNode)
        {
            path.Add(currentNode);
            currentNode = currentNode.parent;
        }
        path.Reverse();
        return path;
    }
}