using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.Streets;

namespace Kvartal.Sim.PathFinding;

/// <summary>Walks to the nearest street node, along the streets, then straight to the target.</summary>
public sealed class StreetNavigator(StreetGraph graph, IPathFindingAlgorithm pathFinding) : INavigator
{
    public bool TrySend(Person person, Vector2 target)
    {
        var path = pathFinding.Find(Nearest(person.Position), Nearest(target));
        if (path is null)
        {
            return false;
        }

        person.Path.Clear();
        foreach (var node in path)
        {
            person.Path.Enqueue(graph.Nodes[node].Position);
        }

        person.Path.Enqueue(target);
        return true;
    }

    // A plain scan: fine for a few haulers, needs a spatial grid for thousands.
    private int Nearest(Vector2 position)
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
