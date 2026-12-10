using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;
using Kvartal.Sim.Streets;

namespace Kvartal.Sandbox;

/// <summary>Load generator: sends everyone who has arrived to another random node of the area.</summary>
public sealed class WanderSystem : IWanderSystem
{
    private readonly World _world;
    private readonly StreetGraph _graph;
    private readonly IPathFindingAlgorithm _pathFinding;
    private readonly IReadOnlyList<int> _area;
    private readonly Random _random;
    private readonly Dictionary<Vector2, int> _nodeAt;

    public WanderSystem(
        World world,
        StreetGraph graph,
        IPathFindingAlgorithm pathFinding,
        IReadOnlyList<int> area,
        Random random)
    {
        _world = world;
        _graph = graph;
        _pathFinding = pathFinding;
        _area = area;
        _random = random;
        _nodeAt = area.ToDictionary(i => graph.Nodes[i].Position);
    }

    public void Step()
    {
        foreach (var person in _world.People.Values)
        {
            // Owned people are not ours to send around. Someone with an empty path stands exactly on a node.
            if (person.Owner is not null || person.Path.Count > 0 || !_nodeAt.TryGetValue(person.Position, out var from))
            {
                continue;
            }

            var path = _pathFinding.Find(from, _area[_random.Next(_area.Count)]);
            if (path is null)
            {
                continue;
            }

            foreach (var node in path.Skip(1))
            {
                person.Path.Enqueue(_graph.Nodes[node].Position);
            }
        }
    }
}
