using UnityEngine;

public class Node
{
    // Environmental states
    public bool isWalkable;          // True = clear path, False = blocked by dynamic obstacle
    public Vector3 worldPosition;    // Actual X, Y, Z coordinates in the Unity scene

    // 3D Matrix grid index positioning
    public int gridX;
    public int gridY;
    public int gridZ;

    // Core variables for your independent variable algorithms
    public float gCost;              // Step cost from start node (Dijkstra and A*)
    public float hCost;              // Heuristic estimate to target node (A* only)
    public Node parent;              // Link pointer to retrace the final optimal path

    // Fast property helper for A* evaluation sorting
    public float fCost => gCost + hCost;

    // Constructor to initialize each 3D voxel node
    public Node(bool walkable, Vector3 position, int x, int y, int z)
    {
        isWalkable = walkable;
        worldPosition = position;
        gridX = x;
        gridY = y;
        gridZ = z;
    }
}