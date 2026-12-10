using Kvartal.Sim.Model;

namespace Kvartal.Sim.Snapshots;

public sealed class SnapshotBuilder(World world) : ISnapshotBuilder
{
    public Snapshot Build(long tick)
    {
        var people = world.People.Values
            .Select(p => new PersonSnapshot(p.Id.Value, p.Position.X, p.Position.Y))
            .ToArray();
        return new Snapshot(tick, people);
    }
}
