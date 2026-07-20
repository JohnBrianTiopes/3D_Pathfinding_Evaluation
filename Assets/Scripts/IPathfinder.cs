using System.Collections.Generic;

public interface IPathfinder
{
    // Now cleanly aligned across driver and algorithms
    PathResult FindPath(Node startNode, Node targetNode, Node[,,] grid);
}