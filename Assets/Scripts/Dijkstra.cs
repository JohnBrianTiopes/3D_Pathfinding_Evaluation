using System.Collections.Generic;
using UnityEngine;

public class Dijkstra : MonoBehaviour, IPathfinder
{
    public PathResult FindPath(Node startNode, Node targetNode, Node[,,] grid)
    {
        int nodesExpanded = 0;

        List<Node> openSet = new List<Node>();
        HashSet<Node> closedSet = new HashSet<Node>();

        // TRADITIONAL DIJKSTRA STEP: Initialize all nodes in the grid to infinity
        int sizeX = grid.GetLength(0);
        int sizeY = grid.GetLength(1);
        int sizeZ = grid.GetLength(2);

        for (int x = 0; x < sizeX; x++)
        {
            for (int y = 0; y < sizeY; y++)
            {
                for (int z = 0; z < sizeZ; z++)
                {
                    if (grid[x, y, z] != null)
                    {
                        grid[x, y, z].gCost = float.MaxValue; // Set distance to infinity
                        grid[x, y, z].parent = null;          // Clear previous parents
                    }
                }
            }
        }

        // Start node distance is 0
        startNode.gCost = 0;
        openSet.Add(startNode);

        while (openSet.Count > 0)
        {
            // Find the node with the absolute lowest accumulated distance (gCost)
            Node currentNode = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].gCost < currentNode.gCost)
                {
                    currentNode = openSet[i];
                }
            }

            openSet.Remove(currentNode);
            closedSet.Add(currentNode);

            nodesExpanded++;

            if (currentNode == targetNode)
            {
                List<Node> calculatedPath = RetracePath(startNode, targetNode);
                return new PathResult(calculatedPath, nodesExpanded);
            }

            foreach (Node neighbor in GetNeighbors(currentNode, grid))
            {
                if (!neighbor.isWalkable || closedSet.Contains(neighbor))
                {
                    continue;
                }

                // Relaxation step
                float newMovementCostToNeighbor = currentNode.gCost + GetDistance(currentNode, neighbor);

                // If we found a shorter path to the neighbor, update its distance
                if (newMovementCostToNeighbor < neighbor.gCost)
                {
                    neighbor.gCost = newMovementCostToNeighbor;
                    neighbor.parent = currentNode;

                    if (!openSet.Contains(neighbor))
                    {
                        openSet.Add(neighbor);
                    }
                }
            }
        }

        return new PathResult(new List<Node>(), nodesExpanded);
    }

    private List<Node> RetracePath(Node startNode, Node endNode)
    {
        List<Node> path = new List<Node>();
        Node currentNode = endNode;
        int safetyCounter = 0;

        while (currentNode != startNode)
        {
            path.Add(currentNode);
            currentNode = currentNode.parent;

            safetyCounter++;
            if (safetyCounter > 10000)
            {
                Debug.LogError("Infinite loop detected in RetracePath! Breaking loop.");
                return new List<Node>();
            }
        }
        path.Reverse();

        return path;
    }

    private List<Node> GetNeighbors(Node node, Node[,,] grid)
    {
        List<Node> neighbors = new List<Node>();
        int sizeX = grid.GetLength(0);
        int sizeY = grid.GetLength(1);
        int sizeZ = grid.GetLength(2);

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && y == 0 && z == 0) continue;

                    int checkX = node.gridX + x;
                    int checkY = node.gridY + y;
                    int checkZ = node.gridZ + z;

                    if (checkX >= 0 && checkX < sizeX &&
                        checkY >= 0 && checkY < sizeY &&
                        checkZ >= 0 && checkZ < sizeZ)
                    {
                        neighbors.Add(grid[checkX, checkY, checkZ]);
                    }
                }
            }
        }

        return neighbors;
    }

    private float GetDistance(Node nodeA, Node nodeB)
    {
        return Vector3.Distance(nodeA.worldPosition, nodeB.worldPosition);
    }
}