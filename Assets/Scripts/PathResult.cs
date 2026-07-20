using System.Collections.Generic;

public class PathResult
{
    public List<Node> Path { get; private set; }
    public int NodesExpanded { get; private set; }
    public bool Success { get; private set; }

    public PathResult(List<Node> path, int nodesExpanded)
    {
        Path = path;
        NodesExpanded = nodesExpanded;
        Success = path != null && path.Count > 0;
    }
}