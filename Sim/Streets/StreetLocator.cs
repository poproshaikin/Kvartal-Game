using System.Numerics;

namespace Kvartal.Sim.Streets;

/// <summary>A plain scan: fine for a few haulers, needs a spatial grid for thousands.</summary>
public sealed class StreetLocator(StreetGraph graph) : IStreetLocator
{
    public int Nearest(Vector2 position)
    {
        var best = 0;
        var bestDistance = float.MaxValue;
        for (var i = 0; i < graph.Nodes.Length; i++)
        {
            var distance = Vector2.DistanceSquared(graph.Nodes[i].Position, position);
            if (distance < bestDistance)
            {
                best = i;
                bestDistance = distance;
            }
        }

        return best;
    }
}
