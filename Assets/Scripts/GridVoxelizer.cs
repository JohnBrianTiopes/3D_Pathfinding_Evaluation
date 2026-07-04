using System.Collections.Generic;
using UnityEngine;

public class GridVoxelizer : MonoBehaviour
{
    [Header("Grid Dimensions")]
    public Vector3 gridWorldSize;     // Total width, height, and depth of the testing arena
    public float nodeRadius;          // Size radius of each individual voxel node

    [Header("Layer Masks for Obstacles")]
    public LayerMask unwalkableMask;  // Collision layer used to detect static/dynamic obstacles

    [Header("Presentation Settings (Defense Mode)")]
    public bool instantiatePhysicalCubes = true; // Set to TRUE for your defense presentation!
    public GameObject voxelCubePrefab;             // Drag a simple cube prefab here
    public Material walkableMaterial;             // Green/White transparent material
    public Material blockedMaterial;              // Red transparent material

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
    /// and optionally create physical mesh representations for defense presentation.
    /// </summary>
    public void CreateGrid()
    {
        grid = new Node[gridSizeX, gridSizeY, gridSizeZ];

        // Calculate the bottom-left-back baseline starting point of our 3D world
        Vector3 worldBottomLeft = transform.position
            - Vector3.right * gridWorldSize.x / 2
            - Vector3.up * gridWorldSize.y / 2
            - Vector3.forward * gridWorldSize.z / 2;

        // Container GameObject to keep the Hierarchy window clean
        GameObject container = new GameObject("VoxelDisplayContainer");
        container.transform.parent = this.transform;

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

                    // --- PRESENTATION RENDERING ---
                    if (instantiatePhysicalCubes && voxelCubePrefab != null)
                    {
                        // Spawn a physical game cube in the scene
                        GameObject cubeDisplay = Instantiate(voxelCubePrefab, worldPoint, Quaternion.identity);
                        cubeDisplay.transform.localScale = Vector3.one * (nodeDiameter * 0.95f); // Minor gap for grid layout clarity
                        cubeDisplay.transform.parent = container.transform;

                        // Set the correct material based on walkability
                        MeshRenderer mr = cubeDisplay.GetComponent<MeshRenderer>();
                        if (mr != null)
                        {
                            mr.material = (isWalkable) ? walkableMaterial : blockedMaterial;
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Helper property tool to pass the runtime grid configuration to your pathfinder algorithms
    /// </summary>
    public Node[,,] GetGrid => grid;

    /// <summary>
    /// Draws a visual 3D representation of the voxel grid inside the Unity Scene View
    /// </summary>
    private void OnDrawGizmos()
    {
        // Draw a wireframe bounding box showing the boundaries of your entire testing arena
        Gizmos.DrawWireCube(transform.position, gridWorldSize);

        if (grid != null && !instantiatePhysicalCubes)
        {
            // Loop through your 3D array matrix to draw each individual node (Only if physical cubes are off)
            foreach (Node n in grid)
            {
                Gizmos.color = (n.isWalkable) ? new Color(1, 1, 1, 0.3f) : new Color(1, 0, 0, 0.8f);
                Gizmos.DrawCube(n.worldPosition, Vector3.one * (nodeDiameter * 0.9f));
            }
        }
    }
}