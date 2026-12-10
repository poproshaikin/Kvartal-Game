using System.Numerics;
using Kvartal.Sim.Streets;

namespace Kvartal.Sandbox;

public sealed class AreaPicker(StreetGraph graph, IStreetConnectivity connectivity) : IAreaPicker
{
    public IReadOnlyList<int> Pick(Vector2 center, float radius)
    {
        var inside = Enumerable.Range(0, graph.Nodes.Length)
            .Where(i => Vector2.Distance(graph.Nodes[i].Position, center) <= radius)
            .ToArray();
        if (inside.Length == 0)
        {
            return inside;
        }

        // Skip stray pieces: keep what connects to the node closest to the center.
        var middle = inside.MinBy(i => Vector2.DistanceSquared(graph.Nodes[i].Position, center));
        return inside.Where(i => connectivity.AreConnected(i, middle)).ToArray();
    }
}
