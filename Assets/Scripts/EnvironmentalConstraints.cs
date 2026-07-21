using System;
using System.Collections.Generic;
using UnityEngine;

public class EnvironmentalConstraints : MonoBehaviour
{
    [System.Serializable]
    public class ObstacleType
    {
        public string name = "Obstacle";
        public GameObject prefab;
        [Range(0, 100)] public int spawnWeight = 10; // Higher number = spawns more frequently
        public Vector3 positionOffset = Vector3.zero; // Fine-tune height/centering
    }

    [Header("Obstacle Pool Configuration")]
    public List<ObstacleType> obstacleTypes = new List<ObstacleType>();

    [Header("Spawn Settings")]
    public Transform obstacleContainer;
    public Vector3 spawnAreaSize = new Vector3(80, 0, 80);
    public int totalObstaclesToSpawn = 25;
    public LayerMask obstacleLayer;

    [Header("Safe Zone Settings")]
    public Transform startMarker;
    public Transform targetMarker;
    public float safeRadius = 4f;

    private List<GameObject> spawnedObstacles = new List<GameObject>();

    private void Awake()
    {
        GenerateObstacles();
    }

    [ContextMenu("Generate Obstacles")]
    public void GenerateObstacles()
    {
        ClearObstacles();

        if (obstacleTypes == null || obstacleTypes.Count == 0)
        {
            Debug.LogWarning("No obstacle types configured in EnvironmentalConstraints!");
            return;
        }

<<<<<<< Updated upstream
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
=======
        int totalWeight = 0;
        foreach (var type in obstacleTypes)
>>>>>>> Stashed changes
        {
            if (type.prefab != null) totalWeight += type.spawnWeight;
        }

        if (totalWeight <= 0)
        {
            Debug.LogWarning("Total spawn weight is 0. Check your obstacle configurations!");
            return;
        }

        int targetLayerIndex = GetLayerIndexFromMask(obstacleLayer);

        for (int i = 0; i < totalObstaclesToSpawn; i++)
        {
            ObstacleType selectedType = GetRandomObstacleType(totalWeight);
            if (selectedType == null || selectedType.prefab == null) continue;

            Vector3 spawnPos = GetRandomPosition();

            // Instantiate with EXACT default prefab rotation (no random tilt/rotation)
            GameObject obj = Instantiate(
                selectedType.prefab,
                spawnPos + selectedType.positionOffset,
                selectedType.prefab.transform.rotation,
                obstacleContainer != null ? obstacleContainer : transform
            );

            // Force instantiated obstacle and its children onto the unwalkable layer
            if (targetLayerIndex >= 0)
            {
                SetLayerRecursively(obj, targetLayerIndex);
            }

            spawnedObstacles.Add(obj);
        }
    }

    public void ClearObstacles()
    {
<<<<<<< Updated upstream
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
=======
        foreach (var obj in spawnedObstacles)
>>>>>>> Stashed changes
        {
            if (obj != null) DestroyImmediate(obj);
        }
        spawnedObstacles.Clear();

        if (obstacleContainer != null)
        {
            for (int i = obstacleContainer.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(obstacleContainer.GetChild(i).gameObject);
            }
        }
    }

    private ObstacleType GetRandomObstacleType(int totalWeight)
    {
        int roll = UnityEngine.Random.Range(0, totalWeight);
        int accumulatedWeight = 0;

        foreach (var type in obstacleTypes)
        {
            if (type.prefab == null || type.spawnWeight <= 0) continue;

            accumulatedWeight += type.spawnWeight;
            if (roll < accumulatedWeight)
            {
                return type;
            }
        }

        return obstacleTypes[0];
    }

    private Vector3 GetRandomPosition()
    {
        Vector3 spawnPos;
        int attempts = 0;

        do
        {
            float x = UnityEngine.Random.Range(-spawnAreaSize.x / 2f, spawnAreaSize.x / 2f);
            float z = UnityEngine.Random.Range(-spawnAreaSize.z / 2f, spawnAreaSize.z / 2f);
            spawnPos = transform.position + new Vector3(x, 0, z);
            attempts++;

            bool tooCloseToStart = startMarker != null && Vector3.Distance(spawnPos, startMarker.position) < safeRadius;
            bool tooCloseToTarget = targetMarker != null && Vector3.Distance(spawnPos, targetMarker.position) < safeRadius;

            if (!tooCloseToStart && !tooCloseToTarget) break;

        } while (attempts < 100);

        return spawnPos;
    }

    private int GetLayerIndexFromMask(LayerMask mask)
    {
        int layerVal = mask.value;
        if (layerVal == 0) return -1;

        int layerIndex = 0;
        while (layerVal > 1)
        {
            layerVal >>= 1;
            layerIndex++;
        }
        return layerIndex;
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        if (obj == null) return;
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            if (child != null)
            {
                SetLayerRecursively(child.gameObject, newLayer);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, spawnAreaSize);
    }
}