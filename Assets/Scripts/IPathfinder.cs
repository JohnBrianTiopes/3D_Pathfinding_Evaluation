using System.Collections.Generic;

public interface IPathfinder
{
    // Master structural template that Dijkstra, A*, and 3D JPS must implement
    List<Node> FindPath(Node startNode, Node targetNode, Node[,,] grid);
}