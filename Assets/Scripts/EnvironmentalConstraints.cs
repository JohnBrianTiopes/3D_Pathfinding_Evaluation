using UnityEngine;

public class EnvironmentalConstraints : MonoBehaviour
{
    [Header("References")]
    public GridVoxelizer gridSystem;      // Drag your PathfindingGrid here
    public GameObject wallPrefab;         // Drag your DynamicWall prefab here
    public Transform startMarker;         // Drag your StartMarker here
    public Transform targetMarker;        // Drag your TargetMarker here

    [Header("Generation Settings")]
    public int numberOfWalls = 5;
    public Vector3 wallScale = new Vector3(5f, 4f, 1f);

    private void Start()
    {
        if (gridSystem == null || wallPrefab == null || startMarker == null || targetMarker == null)
        {
            Debug.LogError("Please assign all references (Grid, Wall, and Markers) in the inspector!");
            return;
        }

        // 1. Spawn the dynamic walls FIRST so they exist in the physics world
        GenerateDynamicObstacles();
        RandomizePositions();
<<<<<<< Updated upstream
=======

        // 2. NOW tell the voxelizer to scan the scene and create the grid representation
        gridSystem.CreateGrid();

        PathfindingDriver driver = gridSystem.GetComponent<PathfindingDriver>();
        if (driver != null)
        {
            Debug.Log("Arena setup complete. Press [SPACE] to execute benchmarking run.");
        }
>>>>>>> Stashed changes
    }

    public void GenerateDynamicObstacles()
    {
        Vector3 center = gridSystem.transform.position;
        Vector3 size = gridSystem.gridWorldSize;

        float minX = center.x - (size.x / 2f) + (wallScale.x / 2f);
        float maxX = center.x + (size.x / 2f) - (wallScale.x / 2f);
        float minZ = center.z - (size.z / 2f) + (wallScale.z / 2f);
        float maxZ = center.z + (size.z / 2f) - (wallScale.z / 2f);
        float groundY = center.y;

        for (int i = 0; i < numberOfWalls; i++)
        {
            float randomX = Random.Range(minX, maxX);
            float randomZ = Random.Range(minZ, maxZ);
            Vector3 spawnPosition = new Vector3(randomX, groundY, randomZ);

            // 0 or 90 degree maze variation
            Quaternion randomRotation = Quaternion.Euler(0, Random.Range(0, 2) * 90f, 0);

            GameObject spawnedWall = Instantiate(wallPrefab, spawnPosition, randomRotation);
            spawnedWall.transform.localScale = wallScale;
            spawnedWall.transform.parent = this.transform;
        }
    }

    /// <summary>
    /// Places the Start and Target markers at completely randomized locations within the 30x10x30 grid boundaries.
    /// </summary>
    public void RandomizePositions()
    {
        Vector3 center = gridSystem.transform.position;
        Vector3 size = gridSystem.gridWorldSize;

        // Keep markers safely 1.5 units inside the outer boundaries
        float padding = 1.5f;
        float minX = center.x - (size.x / 2f) + padding;
        float maxX = center.x + (size.x / 2f) - padding;
        float minZ = center.z - (size.z / 2f) + padding;
        float maxZ = center.z + (size.z / 2f) - padding;

        // Floating height above the ground level of the grid
        float floatY = center.y;

        // 1. Assign Random Position to Start Marker
        Vector3 randomStartPos = new Vector3(Random.Range(minX, maxX), floatY, Random.Range(minZ, maxZ));
        startMarker.position = randomStartPos;

        // 2. Assign Random Position to Target Marker
        Vector3 randomTargetPos = new Vector3(Random.Range(minX, maxX), floatY, Random.Range(minZ, maxZ));

        // Simple safety check to ensure target doesn't accidentally spawn right on top of the start
        while (Vector3.Distance(randomStartPos, randomTargetPos) < 10f)
        {
            randomTargetPos = new Vector3(Random.Range(minX, maxX), floatY, Random.Range(minZ, maxZ));
        }

        targetMarker.position = randomTargetPos;
    }
}