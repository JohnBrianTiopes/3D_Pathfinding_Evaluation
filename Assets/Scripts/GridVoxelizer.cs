using UnityEngine;
using System.Collections.Generic;

public class GridVoxelizer : MonoBehaviour
{
    public Vector3 gridWorldSize = new Vector3(30f, 10f, 30f);
    public float nodeRadius = 1f;
    public LayerMask unwalkableMask;

    private Node[,,] grid;
    private float nodeDiameter;
    private int gridSizeX, gridSizeY, gridSizeZ;

    private void Awake()
    {
        nodeDiameter = nodeRadius * 2f;
        gridSizeX = Mathf.RoundToInt(gridWorldSize.x / nodeDiameter);
        gridSizeY = Mathf.RoundToInt(gridWorldSize.y / nodeDiameter);
        gridSizeZ = Mathf.RoundToInt(gridWorldSize.z / nodeDiameter);
    }

    public void CreateGrid()
    {
        grid = new Node[gridSizeX, gridSizeY, gridSizeZ];
        Vector3 worldBottomLeft = transform.position - Vector3.right * (gridWorldSize.x / 2f) - Vector3.up * (gridWorldSize.y / 2f) - Vector3.forward * (gridWorldSize.z / 2f);

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                for (int z = 0; z < gridSizeZ; z++)
                {
                    Vector3 worldPoint = worldBottomLeft +
                                         Vector3.right * (x * nodeDiameter + nodeRadius) +
                                         Vector3.up * (y * nodeDiameter + nodeRadius) +
                                         Vector3.forward * (z * nodeDiameter + nodeRadius);

                    // Tight physics bubble so lanes stay wide open
                    bool walkable = !Physics.CheckSphere(worldPoint, nodeRadius * 0.4f, unwalkableMask);

                    // Pure layout matching
                    grid[x, y, z] = new Node(walkable, worldPoint, x, y, z);
                }
            }
        }
    }

    public Node NodeFromWorldPoint(Vector3 worldPosition)
    {
        // Subtract the transform position so the coordinate system is relative to the grid center
        float percentX = ((worldPosition.x - transform.position.x) + gridWorldSize.x / 2f) / gridWorldSize.x;
        float percentY = ((worldPosition.y - transform.position.y) + gridWorldSize.y / 2f) / gridWorldSize.y;
        float percentZ = ((worldPosition.z - transform.position.z) + gridWorldSize.z / 2f) / gridWorldSize.z;

        percentX = Mathf.Clamp01(percentX);
        percentY = Mathf.Clamp01(percentY);
        percentZ = Mathf.Clamp01(percentZ);

        int x = Mathf.RoundToInt((gridSizeX - 1) * percentX);
        int y = Mathf.RoundToInt((gridSizeY - 1) * percentY);
        int z = Mathf.RoundToInt((gridSizeZ - 1) * percentZ);

        return grid[x, y, z];
    }

    public List<Node> GetNeighbors(Node node)
    {
        List<Node> neighbors = new List<Node>();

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

                    if (checkX >= 0 && checkX < gridSizeX && checkY >= 0 && checkY < gridSizeY && checkZ >= 0 && checkZ < gridSizeZ)
                    {
                        neighbors.Add(grid[checkX, checkY, checkZ]);
                    }
                }
            }
        }
        return neighbors;
    }

    public Node[,,] GetGrid() => grid;

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position, gridWorldSize);

        if (grid != null)
        {
            foreach (Node n in grid)
            {
                if (n != null && !n.isWalkable)
                {
                    Gizmos.color = new Color(1f, 0f, 0f, 0.4f);
                    Gizmos.DrawCube(n.worldPosition, Vector3.one * (nodeDiameter - 0.1f));
                }
            }
        }
    }
}