using System.Numerics;
using Kvartal.Sim.Streets;

namespace Kvartal.Sim.PathFinding;

/// <summary>A* with straight-line distance as the heuristic. Not thread safe: buffers are reused.</summary>
public sealed class AStarPathFindingAlgorithm(StreetGraph graph, IStreetConnectivity connectivity)
    : IPathFindingAlgorithm
{
    private readonly float[] _cost = new float[graph.Nodes.Length];
    private readonly int[] _cameFrom = new int[graph.Nodes.Length];

    // A node's entry is valid only if its stamp equals the current search number,
    // so the buffers never need clearing.
    private readonly int[] _seen = new int[graph.Nodes.Length];
    private readonly int[] _closed = new int[graph.Nodes.Length];
    private int _search;

    private readonly PriorityQueue<int, float> _open = new();

    public IReadOnlyList<int>? Find(int from, int to)
    {
        // Without this A* would explore the whole piece of the graph before giving up.
        if (!connectivity.AreConnected(from, to))
        {
            return null;
        }

        _search++;
        _open.Clear();

        var goal = graph.Nodes[to].Position;
        _cost[from] = 0;
        _seen[from] = _search;
        _open.Enqueue(from, 0);

        while (_open.TryDequeue(out var current, out _))
        {
            if (current == to)
            {
                return Restore(from, to);
            }

            // The queue may hold outdated duplicates of an already expanded node.
            if (_closed[current] == _search)
            {
                continue;
            }

            _closed[current] = _search;

            foreach (var edge in graph.Nodes[current].Edges)
            {
                var cost = _cost[current] + edge.Length;
                if (_seen[edge.To] == _search && cost >= _cost[edge.To])
                {
                    continue;
                }

                _seen[edge.To] = _search;
                _cost[edge.To] = cost;
                _cameFrom[edge.To] = current;
                _open.Enqueue(edge.To, cost + Vector2.Distance(graph.Nodes[edge.To].Position, goal));
            }
        }

        return null;
    }

    private List<int> Restore(int from, int to)
    {
        var path = new List<int> { to };
        for (var node = to; node != from;)
        {
            node = _cameFrom[node];
            path.Add(node);
        }

        path.Reverse();
        return path;
    }
}
