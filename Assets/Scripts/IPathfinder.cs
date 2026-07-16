using System.Collections.Generic;

public interface IPathfinder
{
    // Now returns a PathResult containing both the path list and expansion metrics
    PathResult FindPath(Node startNode, Node targetNode, Node[,,] grid);
}

public class PathResult
{
    public List<Node> Path; 
    public int NodesExpanded; // Metric 2.3

    public PathResult(List<Node> path, int nodesExpanded)
    {
        Path = path;
        NodesExpanded = nodesExpanded;
    }
}