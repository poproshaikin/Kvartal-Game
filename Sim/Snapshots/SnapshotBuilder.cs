using Kvartal.Sim.Model;
using Kvartal.Sim.Systems;

namespace Kvartal.Sim.Snapshots;

public sealed class SnapshotBuilder(
    World world, IConsumptionSystem consumption, IInfluenceSystem influence, PlayerId viewer) : ISnapshotBuilder
{
    public Snapshot Build(long tick)
    {
        var people = world.People.Values
            .Select(p => new PersonSnapshot(p.Id.Value, p.Position.X, p.Position.Y))
            .ToArray();

        var sites = world.Sites.Values
            // Other players' posts are not shown: they are only marks on their owner's map.
            .Where(s => !Untouched(s) && (s.Guards is null || s.Owner == viewer))
            .Select(s => new SiteSnapshot(
                s.Id.Value,
                s.Kind,
                s.Position.X,
                s.Position.Y,
                s.IsHeadquarters,
                s.Production?.Outputs.Select(o => o.Resource.Value).ToArray() ?? [],
                s.Stock.Amounts.ToDictionary(a => a.Key.Value, a => a.Value),
                s.Stock.Capacity.ToDictionary(c => c.Key.Value, c => c.Value),
                consumption.DaysLeft(s).ToDictionary(d => d.Key.Value, d => d.Value),
                world.Communities.Values.FirstOrDefault(c => c.SupplyPoint == s.Id)?.Residents,
                s.Repair is { } job ? job.Done / job.Seconds : null,
                s.Broken
                    ? s.Repair!.Needs.ToDictionary(n => n.Resource.Value, n => n.Amount)
                    : new Dictionary<string, double>(),
                s.Power is { } power && !s.Broken ? power.Quarters : [],
                s.Guards is null
                    ? null
                    : world.People.Values.Count(p => p.Current is Guarding g && g.Post == s.Id && p.Path.Count == 0),
                s.Guards?.Keep))
            .ToArray();

        var routes = world.Routes.Values
            .Select(r => new RouteSnapshot(r.Id.Value, r.From.Value, r.To.Value))
            .ToArray();

        var workers = world.People.Values
            .Where(p => p.Owner == viewer)
            .Select(p => new WorkerSnapshot(
                p.Id.Value,
                p.Cargo.Amounts.Values.Sum(),
                p.Idle,
                p.Current is Repairing,
                p.OnThreat,
                p.Current switch
                {
                    Threatened => "threatened",
                    Fleeing => "fleeing",
                    Fighting => "fighting",
                    Recovering => "recovering",
                    Moving => p.Path.Count > 0 ? "moving" : "holding",
                    Attacking => "attacking",
                    Intercepting => "intercepting",
                    Guarding => p.Path.Count > 0 ? "toPost" : "onPost",
                    _ => null,
                },
                Math.Max(0, p.Health),
                p.Assignments.Select(Describe).ToArray()))
            .ToArray();

        var communities = world.Communities.Values
            .Select(c => new CommunitySnapshot(
                c.QuarterId,
                c.SupplyPoint.Value,
                influence.Of(c, viewer),
                c.Memory.Where(m => m.Key.Player == viewer).ToDictionary(m => m.Key.Kind.ToString(), m => m.Value)))
            .ToArray();

        var vehicles = world.Vehicles.Values
            .Select(v => new VehicleSnapshot(v.Id.Value, v.Kind, v.Position.X, v.Position.Y, world.DriverOf(v)?.Id.Value))
            .ToArray();

        var hostiles = world.People.Values
            .Where(p => p.Owner is { } owner && owner != viewer)
            .Select(p => p.Id.Value)
            .ToArray();

        return new Snapshot(tick, people, sites, routes, workers, communities, vehicles, hostiles);
    }

    private static bool Untouched(Site site) =>
        site.Power is not null && site.Repair is { Done: 0 } && site.Stock.Amounts.Count == 0;

    private static AssignmentSnapshot Describe(Assignment assignment) => assignment.Work switch
    {
        Haul haul => new AssignmentSnapshot(
            assignment.Id.Value, assignment.Priority, haul.Resource.Value, Route: haul.Route.Value),
        Deliver order => new AssignmentSnapshot(
            assignment.Id.Value, assignment.Priority, order.Resource.Value,
            From: order.From?.Value, To: order.To.Value, Amount: order.Amount),
        TakeVehicle take => new AssignmentSnapshot(
            assignment.Id.Value, assignment.Priority, "", Vehicle: take.Vehicle.Value),
        Drive drive => new AssignmentSnapshot(
            assignment.Id.Value, assignment.Priority, "", To: drive.To.Value, Vehicle: drive.Vehicle.Value),
        Carry order => new AssignmentSnapshot(
            assignment.Id.Value, assignment.Priority, order.Resource.Value,
            From: (order.From as AtSite)?.Site.Value, To: (order.To as AtSite)?.Site.Value, Amount: order.Amount,
            FromVehicle: (order.From as AtVehicle)?.Vehicle.Value, ToVehicle: (order.To as AtVehicle)?.Vehicle.Value),
        Guard guard => new AssignmentSnapshot(
            assignment.Id.Value, assignment.Priority, "", Post: guard.Post.Value),
        // No resource is involved in a repair.
        Repair repair => new AssignmentSnapshot(
            assignment.Id.Value, assignment.Priority, "", Repair: repair.Site.Value),
        _ => throw new NotSupportedException(assignment.Work.GetType().Name),
    };
}
