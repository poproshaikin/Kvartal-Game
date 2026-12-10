namespace Kvartal.Sim.PathFinding;

public interface IPathFindingAlgorithm
{
    /// <summary>Shortest way between two nodes of the street graph.</summary>
    /// <returns>Node indices including both ends, or null if there is no way.</returns>
    IReadOnlyList<int>? Find(int from, int to);
}
