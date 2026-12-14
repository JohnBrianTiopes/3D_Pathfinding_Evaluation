using System;
using System.Collections.Generic;
using UnityEngine;

public class ModifiedJPS3D : MonoBehaviour, IPathfinder
{
    private Node[,,] grid;
    private int width, height, depth;

    private static readonly List<Vector3Int> All26Directions = Initialize26Directions();

    private static List<Vector3Int> Initialize26Directions()
    {
        List<Vector3Int> dirs = new List<Vector3Int>();
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && y == 0 && z == 0) continue;
                    dirs.Add(new Vector3Int(x, y, z));
                }
            }
        }
        return dirs;
    }

    public PathResult FindPath(Node startNode, Node targetNode, Node[,,] inputGrid)
    {
        this.grid = inputGrid;
        width = grid.GetLength(0);
        height = grid.GetLength(1);
        depth = grid.GetLength(2);

        int nodesExpanded = 0;
        List<Node> openSet = new List<Node>();
        HashSet<Node> closedSet = new HashSet<Node>();

        startNode = ResolveWalkableNode(startNode);
        targetNode = ResolveWalkableNode(targetNode);

        if (startNode == null || targetNode == null)
        {
            Debug.LogWarning("JPS: Start or Target node is not walkable.");
            return new PathResult(new List<Node>(), 0);
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                for (int z = 0; z < depth; z++)
                {
                    if (grid[x, y, z] != null)
                    {
                        grid[x, y, z].gCost = float.MaxValue;
                        grid[x, y, z].hCost = 0;
                        grid[x, y, z].parent = null;
                    }
                }
            }
        }

        startNode.gCost = 0;
        startNode.hCost = GetHeuristic(startNode, targetNode);
        openSet.Add(startNode);

        while (openSet.Count > 0)
        {
            Node current = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                bool lowerF = openSet[i].fCost < current.fCost;
                bool equalF = Mathf.Approximately(openSet[i].fCost, current.fCost);
                bool lowerH = openSet[i].hCost < current.hCost;

                if (lowerF || (equalF && lowerH))
                {
                    current = openSet[i];
                }
            }

            openSet.Remove(current);
            closedSet.Add(current);
            nodesExpanded++;

            if (current.gridX == targetNode.gridX &&
                current.gridY == targetNode.gridY &&
                current.gridZ == targetNode.gridZ)
            {
                List<Node> waypoints = RetracePath(startNode, current);
                List<Node> densePath = InterpolateFullTilePath(startNode, waypoints);
                return new PathResult(densePath, nodesExpanded);
            }

            foreach (Vector3Int dir in All26Directions)
            {
                Node jumpPoint = Jump3D(current.gridX, current.gridY, current.gridZ, dir.x, dir.y, dir.z, targetNode);

                if (jumpPoint != null && !closedSet.Contains(jumpPoint))
                {
                    float dist = Vector3.Distance(current.worldPosition, jumpPoint.worldPosition);
                    float newGCost = current.gCost + dist;

                    if (newGCost < jumpPoint.gCost)
                    {
                        jumpPoint.gCost = newGCost;
                        jumpPoint.hCost = GetHeuristic(jumpPoint, targetNode);
                        jumpPoint.parent = current;

                        if (!openSet.Contains(jumpPoint))
                        {
                            openSet.Add(jumpPoint);
                        }
                    }
                }
            }
        }

        Debug.LogWarning("JPS3D failed to find a valid path to target.");
        return new PathResult(new List<Node>(), nodesExpanded);
    }

    private Node Jump3D(int cx, int cy, int cz, int dx, int dy, int dz, Node target)
    {
        int currX = cx;
        int currY = cy;
        int currZ = cz;

        while (true)
        {
            int nextX = currX + dx;
            int nextY = currY + dy;
            int nextZ = currZ + dz;

            Node nextNode = GetSurfaceWalkableNode(nextX, nextY, nextZ);
            if (nextNode == null) return null;

            if (nextNode.gridX == currX && nextNode.gridY == currY && nextNode.gridZ == currZ)
                return null;

            if (IsDiagonalCornerBlocked(currX, currY, currZ, dx, dy, dz)) return null;

            currX = nextNode.gridX;
            currY = nextNode.gridY;
            currZ = nextNode.gridZ;

            if (currX == target.gridX && currY == target.gridY && currZ == target.gridZ)
                return nextNode;

            if (HasSurfaceForcedNeighbor(currX, currY, currZ, dx, dz))
                return nextNode;

            if (dx != 0 && dz != 0)
            {
                if (Jump3D(currX, currY, currZ, dx, 0, 0, target) != null ||
                    Jump3D(currX, currY, currZ, 0, 0, dz, target) != null)
                {
                    return nextNode;
                }
            }

            if (dy != 0)
            {
                if (dx != 0 && Jump3D(currX, currY, currZ, dx, 0, 0, target) != null) return nextNode;
                if (dz != 0 && Jump3D(currX, currY, currZ, 0, 0, dz, target) != null) return nextNode;
            }
        }
    }

    private bool HasSurfaceForcedNeighbor(int x, int y, int z, int dx, int dz)
    {
        if (dx != 0 && dz == 0)
        {
            Node left = GetSurfaceWalkableNode(x, y, z + 1);
            Node leftNext = GetSurfaceWalkableNode(x + dx, y, z + 1);
            if ((left == null || !left.isWalkable) && (leftNext != null && leftNext.isWalkable)) return true;

            Node right = GetSurfaceWalkableNode(x, y, z - 1);
            Node rightNext = GetSurfaceWalkableNode(x + dx, y, z - 1);
            if ((right == null || !right.isWalkable) && (rightNext != null && rightNext.isWalkable)) return true;
        }
        else if (dz != 0 && dx == 0)
        {
            Node top = GetSurfaceWalkableNode(x + 1, y, z);
            Node topNext = GetSurfaceWalkableNode(x + 1, y, z + dz);
            if ((top == null || !top.isWalkable) && (topNext != null && topNext.isWalkable)) return true;

            Node bottom = GetSurfaceWalkableNode(x - 1, y, z);
            Node bottomNext = GetSurfaceWalkableNode(x - 1, y, z + dz);
            if ((bottom == null || !bottom.isWalkable) && (bottomNext != null && bottomNext.isWalkable)) return true;
        }
        else if (dx != 0 && dz != 0)
        {
            Node obs1 = GetSurfaceWalkableNode(x - dx, y, z);
            Node open1 = GetSurfaceWalkableNode(x - dx, y, z + dz);
            if ((obs1 == null || !obs1.isWalkable) && (open1 != null && open1.isWalkable)) return true;

            Node obs2 = GetSurfaceWalkableNode(x, y, z - dz);
            Node open2 = GetSurfaceWalkableNode(x + dx, y, z - dz);
            if ((obs2 == null || !obs2.isWalkable) && (open2 != null && open2.isWalkable)) return true;
        }

        return false;
    }

    private Node GetSurfaceWalkableNode(int x, int y, int z)
    {
        if (x < 0 || x >= width || z < 0 || z >= depth) return null;

        if (y >= 0 && y < height && grid[x, y, z] != null && grid[x, y, z].isWalkable)
            return grid[x, y, z];

        for (int dy = 1; dy <= 2; dy++)
        {
            if (y + dy < height && grid[x, y + dy, z] != null && grid[x, y + dy, z].isWalkable)
                return grid[x, y + dy, z];

            if (y - dy >= 0 && grid[x, y - dy, z] != null && grid[x, y - dy, z].isWalkable)
                return grid[x, y - dy, z];
        }

        return null;
    }

    private Node ResolveWalkableNode(Node node)
    {
        if (node == null) return null;

        Node direct = GetSurfaceWalkableNode(node.gridX, node.gridY, node.gridZ);
        if (direct != null) return direct;

        Node closest = null;
        float bestDist = float.MaxValue;

        for (int r = 1; r <= 4; r++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    if (Mathf.Abs(dx) != r && Mathf.Abs(dz) != r) continue;

                    Node candidate = GetSurfaceWalkableNode(node.gridX + dx, node.gridY, node.gridZ + dz);
                    if (candidate != null)
                    {
                        float dist = Vector3.Distance(node.worldPosition, candidate.worldPosition);
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            closest = candidate;
                        }
                    }
                }
            }
            if (closest != null) return closest;
        }

        return null;
    }

    private bool IsDiagonalCornerBlocked(int cx, int cy, int cz, int dx, int dy, int dz)
    {
        if (dx != 0 && dz != 0 && dy == 0)
        {
            Node adjX = GetSurfaceWalkableNode(cx + dx, cy, cz);
            Node adjZ = GetSurfaceWalkableNode(cx, cy, cz + dz);
            if ((adjX == null || !adjX.isWalkable) && (adjZ == null || !adjZ.isWalkable))
                return true;
        }
        return false;
    }

    private float GetHeuristic(Node a, Node b)
    {
        return Vector3.Distance(a.worldPosition, b.worldPosition);
    }

    private List<Node> RetracePath(Node start, Node end)
    {
        List<Node> path = new List<Node>();
        Node curr = end;
        while (curr != start && curr != null)
        {
            path.Add(curr);
            curr = curr.parent;
        }
        path.Reverse();
        return path;
    }

    private List<Node> InterpolateFullTilePath(Node startNode, List<Node> waypoints)
    {
        if (waypoints == null || waypoints.Count == 0) return waypoints;

        List<Node> densePath = new List<Node>();
        Node prev = startNode;

        for (int i = 0; i < waypoints.Count; i++)
        {
            Node next = waypoints[i];

            int dx = Math.Sign(next.gridX - prev.gridX);
            int dy = Math.Sign(next.gridY - prev.gridY);
            int dz = Math.Sign(next.gridZ - prev.gridZ);

            int cx = prev.gridX;
            int cy = prev.gridY;
            int cz = prev.gridZ;

            while (cx != next.gridX || cy != next.gridY || cz != next.gridZ)
            {
                if (cx != next.gridX) cx += dx;
                if (cy != next.gridY) cy += dy;
                if (cz != next.gridZ) cz += dz;

                Node nextStep = GetSurfaceWalkableNode(cx, cy, cz);
                if (nextStep != null)
                {
                    cy = nextStep.gridY;
                    densePath.Add(nextStep);
                }
            }

            prev = next;
        }

        return densePath;
    }
}