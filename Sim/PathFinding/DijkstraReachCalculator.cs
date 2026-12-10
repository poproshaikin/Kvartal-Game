using System.Numerics;
using Kvartal.Sim.Streets;

namespace Kvartal.Sim.PathFinding;

/// <param name="walkingSpeed">Meters per second.</param>
public sealed class DijkstraReachCalculator(StreetGraph graph, IStreetLocator locator, float walkingSpeed)
    : IReachCalculator
{
    public IReadOnlyDictionary<int, float> Reach(Vector2 from, float limitSeconds)
    {
        var times = new Dictionary<int, float>();
        var open = new PriorityQueue<int, float>();

        // Getting from the point to the street takes time too.
        var start = locator.Nearest(from);
        open.Enqueue(start, Vector2.Distance(from, graph.Nodes[start].Position) / walkingSpeed);

        // Nodes come out in order of time, so the first visit is the quickest one.
        while (open.TryDequeue(out var node, out var time))
        {
            if (time > limitSeconds || !times.TryAdd(node, time))
            {
                continue;
            }

            foreach (var edge in graph.Nodes[node].Edges)
            {
                if (!times.ContainsKey(edge.To))
                {
                    open.Enqueue(edge.To, time + edge.Length / walkingSpeed);
                }
            }
        }

        return times;
    }
}
