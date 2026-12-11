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

        // Someone already part way along the first street does not walk back to its start.
        var points = path.Select(node => graph.Nodes[node].Position).ToList();
        var passed = points.Count > 1
                     && Vector2.Distance(person.Position, points[1]) < Vector2.Distance(points[0], points[1]);

        person.Path.Clear();
        foreach (var point in points.Skip(passed ? 1 : 0))
        {
            person.Path.Enqueue(point);
        }

        person.Path.Enqueue(target);
        return true;
    }
}
