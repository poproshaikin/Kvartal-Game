using Kvartal.Sim.Model;
using Kvartal.Sim.Streets;

namespace Kvartal.Sandbox;

public sealed class CrowdSpawner(World world, StreetGraph graph, Random random) : ICrowdSpawner
{
    public void Spawn(int count, IReadOnlyList<int> area)
    {
        var next = world.People.Count == 0 ? 0 : world.People.Keys.Max(id => id.Value) + 1;
        for (var i = 0; i < count; i++)
        {
            var id = new PersonId(next + i);
            var node = area[random.Next(area.Count)];
            world.People.Add(id, new Person { Id = id, Position = graph.Nodes[node].Position });
        }
    }
}
