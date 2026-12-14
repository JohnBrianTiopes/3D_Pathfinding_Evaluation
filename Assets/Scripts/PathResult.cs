using System.Collections.Generic;

public class PathResult
{
    public List<Node> Path { get; set; }
    public bool Success { get; set; }
    public float PathLength { get; set; }
    public double ExecutionTimeMs { get; set; }
    public int NodesExpanded { get; set; }

    public PathResult(List<Node> path, bool success)
    {
        Path = path;
        Success = success;
        PathLength = 0f;
        ExecutionTimeMs = 0;
        NodesExpanded = 0;
    }

    public PathResult(List<Node> path, int nodesExpanded, double executionTimeMs = 0)
    {
        Path = path;
        Success = path != null && path.Count > 0;
        NodesExpanded = nodesExpanded;
        ExecutionTimeMs = executionTimeMs;
        PathLength = 0f;
    }

    public PathResult(List<Node> path, bool success, float pathLength, double executionTimeMs, int nodesExpanded)
    {
        Path = path;
        Success = success;
        PathLength = pathLength;
        ExecutionTimeMs = executionTimeMs;
        NodesExpanded = nodesExpanded;
    }
}