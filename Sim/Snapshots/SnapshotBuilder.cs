using Kvartal.Sim.Model;

namespace Kvartal.Sim.Snapshots;

public sealed class SnapshotBuilder(World world) : ISnapshotBuilder
{
    public Snapshot Build(long tick)
    {
        var people = world.People.Values
            .Select(p => new PersonSnapshot(p.Id.Value, p.Position.X, p.Position.Y))
            .ToArray();

        var sites = world.Sites.Values
            .Select(s => new SiteSnapshot(
                s.Id.Value,
                s.Position.X,
                s.Position.Y,
                s.IsHeadquarters,
                s.Production?.Outputs.Select(o => o.Resource.Value).ToArray() ?? [],
                s.Stock.Amounts.ToDictionary(a => a.Key.Value, a => a.Value)))
            .ToArray();

        var workers = world.People.Values
            .Where(p => p.Assignments.Count > 0)
            .Select(p => new WorkerSnapshot(p.Id.Value, p.Cargo.Amounts.Values.Sum(), p.Idle))
            .ToArray();

        return new Snapshot(tick, people, sites, workers);
    }
}
