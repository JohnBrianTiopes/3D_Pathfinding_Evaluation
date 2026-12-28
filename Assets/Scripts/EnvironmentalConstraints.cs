using System.Collections.Generic;
using UnityEngine;

public class EnvironmentalConstraints : MonoBehaviour
{
    [System.Serializable]
    public class ObstacleType
    {
        public string name = "Obstacle";
        public GameObject prefab;
        [Range(0, 100)] public int spawnWeight = 10;
        public Vector3 positionOffset = Vector3.zero;
    }

    [Header("Grid Voxelizer Reference")]
    public GridVoxelizer voxelizer;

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
        if (voxelizer == null) voxelizer = GetComponent<GridVoxelizer>();
        GenerateObstacles();
    }

    [ContextMenu("Generate Obstacles")]
    public void GenerateObstacles()
    {
        ClearObstacles();

        if (obstacleTypes == null || obstacleTypes.Count == 0) return;

        int totalWeight = 0;
        foreach (var type in obstacleTypes)
        {
            if (type.prefab != null) totalWeight += type.spawnWeight;
        }

        if (totalWeight <= 0) return;

        int targetLayerIndex = GetLayerIndexFromMask(obstacleLayer);

        for (int i = 0; i < totalObstaclesToSpawn; i++)
        {
            ObstacleType selectedType = GetRandomObstacleType(totalWeight);
            if (selectedType == null || selectedType.prefab == null) continue;

            Vector3 spawnPos = GetRandomPosition();

            GameObject obj = Instantiate(
                selectedType.prefab,
                spawnPos + selectedType.positionOffset,
                selectedType.prefab.transform.rotation,
                obstacleContainer != null ? obstacleContainer : transform
            );

            if (targetLayerIndex >= 0)
            {
                SetLayerRecursively(obj, targetLayerIndex);
            }

            spawnedObstacles.Add(obj);
        }
    }

    public void ClearObstacles()
    {
        foreach (var obj in spawnedObstacles)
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
            if (roll < accumulatedWeight) return type;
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

            Vector3 rawPos = transform.position + new Vector3(x, 0, z);
            float terrainY = (voxelizer != null)
                ? voxelizer.GetTerrainHeightAtPosition(rawPos)
                : transform.position.y;

            spawnPos = new Vector3(rawPos.x, terrainY, rawPos.z);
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
            if (child != null) SetLayerRecursively(child.gameObject, newLayer);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, spawnAreaSize);
    }
}