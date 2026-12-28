using System.Collections.Generic;
using UnityEngine;

public class GridVoxelizer : MonoBehaviour
{
    [Header("Grid Dimensions")]
    public Vector3 gridWorldSize = new Vector3(100f, 30f, 100f);
    public float nodeRadius = 1.0f;

    [Header("Layer Masks")]
    public LayerMask terrainLayer;
    public LayerMask unwalkableMask;

    [Header("Presentation Settings")]
    public bool drawGizmos = true;

    public Node[,,] grid;
    [HideInInspector] public float nodeDiameter;
    [HideInInspector] public int gridSizeX, gridSizeY, gridSizeZ;

    private ProceduralTerrainMesh terrainMesh;

    private void Awake()
    {
        terrainMesh = GetComponent<ProceduralTerrainMesh>();
        if (terrainMesh != null)
        {
            terrainMesh.GenerateTerrain();
        }

        CreateGrid();
    }

    public void CreateGrid()
    {
        if (nodeRadius <= 0f) nodeRadius = 0.5f;

        nodeDiameter = nodeRadius * 2f;
        gridSizeX = Mathf.RoundToInt(gridWorldSize.x / nodeDiameter);
        gridSizeY = Mathf.RoundToInt(gridWorldSize.y / nodeDiameter);
        gridSizeZ = Mathf.RoundToInt(gridWorldSize.z / nodeDiameter);

        grid = new Node[gridSizeX, gridSizeY, gridSizeZ];

        Vector3 worldBottomLeft = transform.position
            - Vector3.right * (gridWorldSize.x / 2f)
            - Vector3.up * (gridWorldSize.y / 2f)
            - Vector3.forward * (gridWorldSize.z / 2f);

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

                    float groundY = GetTerrainHeightAtPosition(worldPoint);

                    float idealSurfaceY = groundY + nodeRadius;
                    bool isSurfaceBand = Mathf.Abs(worldPoint.y - idealSurfaceY) <= nodeRadius;

                    bool hasObstacle = Physics.CheckSphere(worldPoint, nodeRadius * 0.75f, unwalkableMask);

                    bool isWalkable = isSurfaceBand && !hasObstacle;

                    grid[x, y, z] = new Node(isWalkable, worldPoint, x, y, z);
                }
            }
        }
    }

    public float GetTerrainHeightAtPosition(Vector3 worldPos)
    {
        Vector3 rayStart = new Vector3(worldPos.x, transform.position.y + (gridWorldSize.y / 2f) + 50f, worldPos.z);

        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, gridWorldSize.y + 100f, terrainLayer))
        {
            return hit.point.y;
        }

        if (terrainMesh != null)
        {
            return terrainMesh.GetHeightAtPosition(worldPos);
        }

        return transform.position.y - (gridWorldSize.y / 2f);
    }

    public List<Node> GetNeighbors(Node node)
    {
        List<Node> neighbors = new List<Node>();

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dy == 0 && dz == 0) continue;

                    int checkX = node.gridX + dx;
                    int checkY = node.gridY + dy;
                    int checkZ = node.gridZ + dz;

                    if (checkX >= 0 && checkX < gridSizeX &&
                        checkY >= 0 && checkY < gridSizeY &&
                        checkZ >= 0 && checkZ < gridSizeZ)
                    {
                        neighbors.Add(grid[checkX, checkY, checkZ]);
                    }
                }
            }
        }

        return neighbors;
    }

    public Node GetNodeFromWorldPosition(Vector3 worldPosition)
    {
        float percentX = (worldPosition.x - transform.position.x + gridWorldSize.x / 2f) / gridWorldSize.x;
        float percentY = (worldPosition.y - transform.position.y + gridWorldSize.y / 2f) / gridWorldSize.y;
        float percentZ = (worldPosition.z - transform.position.z + gridWorldSize.z / 2f) / gridWorldSize.z;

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
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, gridWorldSize);

        if (!drawGizmos || grid == null) return;

        foreach (Node n in grid)
        {
            if (n == null) continue;

            if (n.isWalkable)
            {
                Gizmos.color = new Color(0f, 0.6f, 1f, 0.2f);
                Gizmos.DrawWireCube(n.worldPosition, Vector3.one * (nodeDiameter * 0.9f));
            }
            else
            {
                float groundY = GetTerrainHeightAtPosition(n.worldPosition);
                float idealSurfaceY = groundY + nodeRadius;

                if (Mathf.Abs(n.worldPosition.y - idealSurfaceY) <= nodeRadius)
                {
                    Gizmos.color = new Color(1f, 0f, 0f, 0.35f);
                    Gizmos.DrawCube(n.worldPosition, Vector3.one * (nodeDiameter * 0.8f));
                }
            }
        }
    }
}