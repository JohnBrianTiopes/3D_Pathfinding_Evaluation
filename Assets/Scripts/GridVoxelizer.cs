using System.Collections.Generic;
using UnityEngine;

public class GridVoxelizer : MonoBehaviour
{
    [Header("Grid Dimensions")]
    public Vector3 gridWorldSize;     // Total width, height, and depth of the testing arena
    public float nodeRadius;          // Size radius of each individual voxel node

    [Header("Layer Masks for Obstacles")]
    public LayerMask unwalkableMask;  // Collision layer used to detect static/dynamic obstacles

    private Node[,,] grid;            // The master 3D spatial matrix matrix
    private float nodeDiameter;
    private int gridSizeX, gridSizeY, gridSizeZ;

    private void Awake()
    {
        // Calculate how many nodes fit along each axis
        nodeDiameter = nodeRadius * 2;
        gridSizeX = Mathf.RoundToInt(gridWorldSize.x / nodeDiameter);
        gridSizeY = Mathf.RoundToInt(gridWorldSize.y / nodeDiameter);
        gridSizeZ = Mathf.RoundToInt(gridWorldSize.z / nodeDiameter);

        CreateGrid();
    }

    /// <summary>
    /// Loops through a 3D coordinate space to instantiate your voxel nodes
    /// and check for environmental obstacle intersections via physics overlap.
    /// </summary>
    public void CreateGrid()
    {
        grid = new Node[gridSizeX, gridSizeY, gridSizeZ];

        // Calculate the bottom-left-back baseline starting point of our 3D world
        Vector3 worldBottomLeft = transform.position
            - Vector3.right * gridWorldSize.x / 2
            - Vector3.up * gridWorldSize.y / 2
            - Vector3.forward * gridWorldSize.z / 2;

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                for (int z = 0; z < gridSizeZ; z++)
                {
                    // Compute the exact mathematical center point of this specific voxel in 3D space
                    Vector3 worldPoint = worldBottomLeft
                        + Vector3.right * (x * nodeDiameter + nodeRadius)
                        + Vector3.up * (y * nodeDiameter + nodeRadius)
                        + Vector3.forward * (z * nodeDiameter + nodeRadius);

                    // Check if a dynamic or static physical obstacle is overlapping inside this voxel unit area
                    bool isWalkable = !Physics.CheckSphere(worldPoint, nodeRadius, unwalkableMask);

                    // Instantiate the pure C# data node inside our multi-dimensional array matrix
                    grid[x, y, z] = new Node(isWalkable, worldPoint, x, y, z);
                }
            }
        }
    }

    /// <summary>
    /// Helper property tool to pass the runtime grid configuration to your pathfinder algorithms
    /// </summary>
    public Node[,,] GetGrid => grid;
}