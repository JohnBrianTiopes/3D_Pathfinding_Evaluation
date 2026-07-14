using System.Collections.Generic;
using UnityEngine;

public class GridVoxelizer : MonoBehaviour
{
    [Header("Grid Dimensions")]
    public Vector3 gridWorldSize = new Vector3(30f, 10f, 30f);
    public float nodeRadius = 0.5f;

    [Header("Layer Masks for Obstacles")]
    public LayerMask unwalkableMask;

    [Header("Presentation Settings (Defense Mode)")]
    public bool instantiatePhysicalCubes = false; // LOCKED TO FALSE FOR CPU SAFETY
    public GameObject voxelCubePrefab;
    public Material walkableMaterial;
    public Material blockedMaterial;

    // Public properties so your Modified 3D JPS can read the matrix layout
    public Node[,,] grid;
    private float nodeDiameter;
    [HideInInspector] public int gridSizeX, gridSizeY, gridSizeZ;

    private GameObject currentContainer;

    private void Awake()
    {
        // Zero-bound check to prevent division-by-zero crashes
        if (nodeRadius <= 0f) nodeRadius = 0.5f;

        nodeDiameter = nodeRadius * 2;
        gridSizeX = Mathf.RoundToInt(gridWorldSize.x / nodeDiameter);
        gridSizeY = Mathf.RoundToInt(gridWorldSize.y / nodeDiameter);
        gridSizeZ = Mathf.RoundToInt(gridWorldSize.z / nodeDiameter);

        // Runs smoothly once at initialization
        CreateGrid();
    }

    /// <summary>
    /// Generates the spatial 3D voxel coordinate matrix safely.
    /// </summary>
    public void CreateGrid()
    {
        if (currentContainer != null)
        {
            Destroy(currentContainer);
        }

        grid = new Node[gridSizeX, gridSizeY, gridSizeZ];

        Vector3 worldBottomLeft = transform.position
            - Vector3.right * gridWorldSize.x / 2
            - Vector3.up * gridWorldSize.y / 2
            - Vector3.forward * gridWorldSize.z / 2;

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

                    // Physical layer overlapping collision scan
                    bool isWalkable = !Physics.CheckSphere(worldPoint, nodeRadius, unwalkableMask);

                    grid[x, y, z] = new Node(isWalkable, worldPoint, x, y, z);

                    // This block will now skip safely unless you explicitly enable it for final rendering
                    if (instantiatePhysicalCubes && voxelCubePrefab != null)
                    {
                        GameObject cubeDisplay = Instantiate(voxelCubePrefab, worldPoint, Quaternion.identity);
                        cubeDisplay.transform.localScale = Vector3.one * (nodeDiameter * 0.95f);
                        cubeDisplay.transform.parent = currentContainer.transform;

                        MeshRenderer mr = cubeDisplay.GetComponent<MeshRenderer>();
                        if (mr != null && walkableMaterial != null && blockedMaterial != null)
                        {
                            mr.material = (isWalkable) ? walkableMaterial : blockedMaterial;
                        }
                    }
                }
            }
        }
        Debug.Log($"🎉 Spatial Discretization Complete! Created a matrix graph of {gridSizeX}x{gridSizeY}x{gridSizeZ} ({grid.Length} total nodes).");
    }

    public Node GetNodeFromWorldPosition(Vector3 worldPosition)
    {
        float percentX = (worldPosition.x + gridWorldSize.x / 2) / gridWorldSize.x;
        float percentY = (worldPosition.y + gridWorldSize.y / 2) / gridWorldSize.y;
        float percentZ = (worldPosition.z + gridWorldSize.z / 2) / gridWorldSize.z;

        percentX = Mathf.Clamp01(percentX);
        percentY = Mathf.Clamp01(percentY);
        percentZ = Mathf.Clamp01(percentZ);

        int x = Mathf.RoundToInt((gridSizeX - 1) * percentX);
        int y = Mathf.RoundToInt((gridSizeY - 1) * percentY);
        int z = Mathf.RoundToInt((gridSizeZ - 1) * percentZ);

        return grid[x, y, z];
    }

    private void OnDrawGizmos()
    {
        // Always draw the outer boundary wireframe box of your 30x10x30 testing arena
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, gridWorldSize);

        // Lightweight Editor View Rendering: Draws node states without lagging your graphics thread
        if (grid != null && !instantiatePhysicalCubes)
        {
            foreach (Node n in grid)
            {
                // Unwalkable nodes show up as sharp red boxes, walkable areas are transparent clear blue outlines
                Gizmos.color = (n.isWalkable) ? new Color(0, 0.5f, 1f, 0.05f) : new Color(1f, 0f, 0f, 0.4f);

                if (!n.isWalkable)
                {
                    Gizmos.DrawCube(n.worldPosition, Vector3.one * (nodeDiameter * 0.9f));
                }
                else
                {
                    Gizmos.DrawWireCube(n.worldPosition, Vector3.one * nodeDiameter);
                }
            }
        }
    }
}