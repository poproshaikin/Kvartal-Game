using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.Streets;

namespace Kvartal.Sim.PathFinding;

/// <summary>Walks to the nearest street node, along the streets, then straight to the target.</summary>
public sealed class StreetNavigator(StreetGraph graph, IStreetLocator locator, IPathFindingAlgorithm pathFinding)
    : INavigator
{
    public bool TrySend(Person person, Vector2 target)
    {
        var path = pathFinding.Find(locator.Nearest(person.Position), locator.Nearest(target));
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
}
