using UnityEngine;
using System.Collections.Generic;
using System.Diagnostics;

[RequireComponent(typeof(LineRenderer))]
public class PathfindingDriver : MonoBehaviour
{
    [Header("References")]
    public GridVoxelizer voxelizer;      // Drag EnvironmentalManager here
    public Transform startMarker;        // Drag StartMarker here
    public Transform targetMarker;       // Drag TargetMarker here

    private IPathfinder pathfinder;
    private LineRenderer lineRenderer;

    // Running metrics for Success Rate (2.4)
    private int totalTrials = 0;
    private int successfulTrials = 0;

    void Start()
    {
        // 1. Tell the voxelizer to generate the grid representation
        if (voxelizer != null)
        {
            voxelizer.CreateGrid();
        }

        pathfinder = GetComponent<IPathfinder>();
        lineRenderer = GetComponent<LineRenderer>();

        if (pathfinder == null)
        {
            UnityEngine.Debug.LogError("No component implementing IPathfinder found on this GameObject!");
        }
    }

    void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            TriggerPathfinding();
        }
    }

    private void TriggerPathfinding()
    {
        if (voxelizer == null || startMarker == null || targetMarker == null || pathfinder == null) return;

        totalTrials++;

        Node startNode = voxelizer.NodeFromWorldPoint(startMarker.position);
        Node targetNode = voxelizer.NodeFromWorldPoint(targetMarker.position);

        // 1. Measure Execution Time (2.2) using high-precision stopwatch
        Stopwatch stopwatch = new Stopwatch();
        stopwatch.Start();

        PathResult result = pathfinder.FindPath(startNode, targetNode, voxelizer.GetGrid());

        stopwatch.Stop();
        double executionTimeMs = stopwatch.Elapsed.TotalMilliseconds;

        // Calculate and display metrics
        if (result != null && result.Path != null && result.Path.Count > 0)
        {
            successfulTrials++;
            float pathOptimality = CalculatePathDistance(result.Path); // Metric 2.1
            float successRate = ((float)successfulTrials / totalTrials) * 100f; // Metric 2.4

            // Print Metrics Report to Console
            UnityEngine.Debug.Log(
                $"=================== PERFORMANCE REPORT ===================\n" +
                $"Algorithm: {pathfinder.GetType().Name}\n" +
                $"[2.1] Path Optimality (Distance): {pathOptimality:F2} units ({result.Path.Count} nodes)\n" +
                $"[2.2] Execution Time: {executionTimeMs:F4} ms\n" +
                $"[2.3] Node Expansion Count: {result.NodesExpanded} nodes\n" +
                $"[2.4] Success Rate: {successRate:F1}% ({successfulTrials}/{totalTrials} trials)\n" +
                $"[2.5] Replanning Efficiency: Recalculated path in {executionTimeMs:F4} ms\n" +
                $"=========================================================="
            );

            DisplayPath(result.Path);
        }
        else
        {
            float successRate = ((float)successfulTrials / totalTrials) * 100f;
            UnityEngine.Debug.LogWarning(
                $"=================== PATHFINDING FAILED ===================\n" +
                $"Algorithm: {pathfinder.GetType().Name}\n" +
                $"[2.2] Execution Time (Failed Search): {executionTimeMs:F4} ms\n" +
                $"[2.3] Node Expansion Count before fail: {result?.NodesExpanded ?? 0} nodes\n" +
                $"[2.4] Success Rate: {successRate:F1}% ({successfulTrials}/{totalTrials} trials)\n" +
                $"=========================================================="
            );
            lineRenderer.positionCount = 0;
        }
    }

    // Helper to calculate physical distance of the generated path
    private float CalculatePathDistance(List<Node> path)
    {
        float distance = 0f;
        // Include start marker to first node distance
        distance += Vector3.Distance(startMarker.position, path[0].worldPosition);

        for (int i = 0; i < path.Count - 1; i++)
        {
            distance += Vector3.Distance(path[i].worldPosition, path[i + 1].worldPosition);
        }

        // Include last node to target marker distance
        distance += Vector3.Distance(path[path.Count - 1].worldPosition, targetMarker.position);
        return distance;
    }

    void DisplayPath(List<Node> path)
    {
        lineRenderer.positionCount = path.Count + 2;
        lineRenderer.SetPosition(0, startMarker.position + Vector3.up * 0.2f);
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 pathPoint = path[i].worldPosition + Vector3.up * 0.2f;
            lineRenderer.SetPosition(i + 1, pathPoint);
        }
        lineRenderer.SetPosition(lineRenderer.positionCount - 1, targetMarker.position + Vector3.up * 0.2f);
    }
}