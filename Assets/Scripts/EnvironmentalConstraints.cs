using UnityEngine;

public class EnvironmentalConstraints : MonoBehaviour
{
    [Header("References")]
    public GridVoxelizer gridSystem;      // Drag your PathfindingGrid here
    public GameObject wallPrefab;         // Drag your DynamicWall prefab here
    public Transform startMarker;         // Drag your StartMarker here
    public Transform targetMarker;        // Drag your TargetMarker here

    [Header("Generation Settings")]
    public int numberOfWalls = 4;
    public Vector3 wallScale = new Vector3(3f, 4f, 1f);

    private void Start()
    {
        if (gridSystem == null || wallPrefab == null || startMarker == null || targetMarker == null)
        {
            Debug.LogError("Please assign all references (Grid, Wall, and Markers) in the inspector!");
            return;
        }

        GenerateDynamicObstacles();
        RandomizePositions();

        gridSystem.CreateGrid();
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

    public void RandomizePositions()
    {
        Vector3 center = gridSystem.transform.position;
        Vector3 size = gridSystem.gridWorldSize;

        float padding = 1.5f;
        float minX = center.x - (size.x / 2f) + padding;
        float maxX = center.x + (size.x / 2f) - padding;
        float minZ = center.z - (size.z / 2f) + padding;
        float maxZ = center.z + (size.z / 2f) - padding;
        float floatY = center.y;

        int obstacleLayerMask = LayerMask.GetMask("Obstacle");

        // 1. Assign Safe Random Position to Start Marker
        Vector3 randomStartPos = Vector3.zero;
        bool safeStartFound = false;
        int safetyLoop1 = 0;

        while (!safeStartFound && safetyLoop1 < 100)
        {
            randomStartPos = new Vector3(Random.Range(minX, maxX), floatY, Random.Range(minZ, maxZ));
            if (!Physics.CheckSphere(randomStartPos, 1f, obstacleLayerMask))
            {
                safeStartFound = true;
            }
            safetyLoop1++;
        }
        startMarker.position = randomStartPos;

        // 2. Assign Safe Random Position to Target Marker
        Vector3 randomTargetPos = Vector3.zero;
        bool safeTargetFound = false;
        int safetyLoop2 = 0;

        while (!safeTargetFound && safetyLoop2 < 100)
        {
            randomTargetPos = new Vector3(Random.Range(minX, maxX), floatY, Random.Range(minZ, maxZ));

            if (Vector3.Distance(randomStartPos, randomTargetPos) >= 10f &&
                !Physics.CheckSphere(randomTargetPos, 1f, obstacleLayerMask))
            {
                safeTargetFound = true;
            }
            safetyLoop2++;
        }
        targetMarker.position = randomTargetPos;
    }
}