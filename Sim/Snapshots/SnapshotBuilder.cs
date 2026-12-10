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
            .Where(p => p.Owner is not null)
            .Select(p => new WorkerSnapshot(
                p.Id.Value,
                p.Cargo.Amounts.Values.Sum(),
                p.Idle,
                p.Assignments
                    .Where(a => a.Work is Haul)
                    .Select(a => (a.Id, a.Priority, Haul: (Haul)a.Work))
                    .Select(a => new AssignmentSnapshot(a.Id.Value, a.Haul.Route.Value, a.Haul.Resource.Value, a.Priority))
                    .ToArray()))
            .ToArray();

        return new Snapshot(tick, people, sites, workers);
    }
}
