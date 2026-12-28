using System.Collections.Generic;

public interface IPathfinder
{
    PathResult FindPath(Node startNode, Node targetNode, Node[,,] grid);
}