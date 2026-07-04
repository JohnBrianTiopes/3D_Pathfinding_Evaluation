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
    public bool instantiatePhysicalCubes = true;
    public GameObject voxelCubePrefab;
    public Material walkableMaterial;
    public Material blockedMaterial;

    private Node[,,] grid;
    private float nodeDiameter;
    private int gridSizeX, gridSizeY, gridSizeZ;

    // Track the active container so we can delete old frames
    private GameObject currentContainer;

    private void Awake()
    {
        nodeDiameter = nodeRadius * 2;
        gridSizeX = Mathf.RoundToInt(gridWorldSize.x / nodeDiameter);
        gridSizeY = Mathf.RoundToInt(gridWorldSize.y / nodeDiameter);
        gridSizeZ = Mathf.RoundToInt(gridWorldSize.z / nodeDiameter);
    }

    // Update is called once per frame - this makes it dynamic!
    private void Update()
    {
        CreateGrid();
    }

    /// <summary>
    /// Cleans up the previous frame's cubes and recalculates the spatial matrix.
    /// </summary>
    public void CreateGrid()
    {
        // 1. CLEAR OLD CUBES: Wipe out the previous frame's container instantly
        if (currentContainer != null)
        {
            Destroy(currentContainer);
        }

        grid = new Node[gridSizeX, gridSizeY, gridSizeZ];

        Vector3 worldBottomLeft = transform.position
            - Vector3.right * gridWorldSize.x / 2
            - Vector3.up * gridWorldSize.y / 2
            - Vector3.forward * gridWorldSize.z / 2;

        // Create a fresh container for this frame's cubes
        currentContainer = new GameObject("DynamicVoxelDisplayContainer");
        currentContainer.transform.parent = this.transform;

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                for (int z = 0; z < gridSizeZ; z++)
                {
                    Vector3 worldPoint = worldBottomLeft
                        + Vector3.right * (x * nodeDiameter + nodeRadius)
                        + Vector3.up * (y * nodeDiameter + nodeRadius)
                        + Vector3.forward * (z * nodeDiameter + nodeRadius);

                    // Re-evaluate collisions in real-time
                    bool isWalkable = !Physics.CheckSphere(worldPoint, nodeRadius, unwalkableMask);

                    grid[x, y, z] = new Node(isWalkable, worldPoint, x, y, z);

                    if (instantiatePhysicalCubes && voxelCubePrefab != null)
                    {
                        GameObject cubeDisplay = Instantiate(voxelCubePrefab, worldPoint, Quaternion.identity);
                        cubeDisplay.transform.localScale = Vector3.one * (nodeDiameter * 0.95f);
                        cubeDisplay.transform.parent = currentContainer.transform;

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

    public Node[,,] GetGrid => grid;

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position, gridWorldSize);

        if (grid != null && !instantiatePhysicalCubes)
        {
            foreach (Node n in grid)
            {
                Gizmos.color = (n.isWalkable) ? new Color(1, 1, 1, 0.3f) : new Color(1, 0, 0, 0.8f);
                Gizmos.DrawCube(n.worldPosition, Vector3.one * (nodeDiameter * 0.9f));
            }
        }
    }
}