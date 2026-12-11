using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

/// <summary>
/// Brings what the repair needs, in as many trips as it takes, then works. Several people finish sooner.
/// </summary>
public sealed class RepairExecutor(World world, INavigator navigator, IInfluenceSystem influence, ILoadCalculator loads)
    : IWorkExecutor
{
    // Amounts are fractional, so "all brought" needs a tolerance.
    private const double Negligible = 1e-6;

    public bool Handles(Work work) => work is Repair;

    public bool Handles(Activity activity) => activity is Repairing;

    public float DistanceTo(Person person, Work work) =>
        Vector2.Distance(person.Position, world.Sites[((Repair)work).Site].Position);

    public IdleReason? TryStart(Person person, Assignment assignment)
    {
        var site = world.Sites[((Repair)assignment.Work).Site];
        if (!site.Broken)
        {
            // Somebody else finished it.
            person.Assignments.Remove(assignment);
            return IdleReason.NoAssignments;
        }

        var needs = site.Repair!.Needs;
        if (needs.Any(n => person.Cargo.Get(n.Resource) > 0))
        {
            return Go(person, assignment.Id, site, null, null, RepairStage.ToSite);
        }

        var missing = needs.Where(n => Missing(person, site, n) > Negligible).ToList();
        if (missing.Count == 0)
        {
            // If everything is on the site, work; if others are still bringing it, wait there too.
            return Go(person, assignment.Id, site, null, null, RepairStage.Working);
        }

        // One kind per trip: the first one that can be found.
        foreach (var need in missing)
        {
            if (Source(person, need.Resource) is { } source)
            {
                return Go(person, assignment.Id, site, source, need.Resource, RepairStage.ToSource);
            }
        }

        return IdleReason.NoMaterials;
    }

    public void Step(Person person, float dt)
    {
        // Still walking.
        if (person.Path.Count > 0)
        {
            return;
        }

        var repairing = (Repairing)person.Current!;
        switch (repairing.Stage)
        {
            case RepairStage.ToSource:
                Load(person, repairing);
                break;
            case RepairStage.ToSite:
                Unload(person, repairing);
                break;
            default:
                Work(person, repairing, dt);
                break;
        }
    }

    public void Cancel(Person person, Assignment removed)
    {
        // A loaded carrier delivers first. What is already done stays done.
        if (person.Current is Repairing { Stage: not RepairStage.ToSite } repairing && repairing.Assignment == removed.Id)
        {
            person.Current = null;
            person.Path.Clear();
        }
    }

    private Site? Source(Person person, ResourceId resource) =>
        world.Sites.Values
            // Not what was brought for another repair, and not a community's things without a direct order.
            .Where(s => !s.Broken && s.Stock.Get(resource) > 0
                && (s.Owner is null || s.Owner == person.Owner)
                && world.Communities.Values.All(c => c.SupplyPoint != s.Id))
            .MinBy(s => Vector2.DistanceSquared(s.Position, person.Position));

    private IdleReason? Go(
        Person person, AssignmentId assignment, Site site, Site? source, ResourceId? resource, RepairStage stage)
    {
        if (!navigator.TrySend(person, (source ?? site).Position))
        {
            return IdleReason.NoPath;
        }

        person.Current = new Repairing(assignment, site.Id, source?.Id, resource, stage);
        return null;
    }

    private void Load(Person person, Repairing repairing)
    {
        var site = world.Sites[repairing.Site];
        var source = world.Sites[repairing.From!.Value];
        var resource = repairing.Resource!.Value;
        var need = site.Repair!.Needs.First(n => n.Resource == resource);
        var amount = Math.Min(
            Math.Min(source.Stock.Get(resource), loads.Room(person, resource)),
            Missing(person, site, need));
        var load = new ResourceAmount(resource, amount);
        if (amount <= Negligible || !source.Stock.TryTake([load]))
        {
            person.Current = null;
            return;
        }

        influence.Taken(source.Id, person.Owner, resource, amount);
        person.Cargo.Add(load);
        if (!navigator.TrySend(person, site.Position))
        {
            person.Current = null;
            return;
        }

        person.Current = repairing with { From = null, Resource = null, Stage = RepairStage.ToSite };
    }

    private void Unload(Person person, Repairing repairing)
    {
        var site = world.Sites[repairing.Site];
        foreach (var need in site.Repair!.Needs)
        {
            var cargo = new ResourceAmount(need.Resource, person.Cargo.Get(need.Resource));
            var added = site.Stock.Add(cargo);
            person.Cargo.TryTake([cargo with { Amount = added }]);
        }

        // Free to choose again: another trip, or the work itself.
        person.Current = null;
    }

    private void Work(Person person, Repairing repairing, float dt)
    {
        var site = world.Sites[repairing.Site];
        var job = site.Repair!;
        if (!job.Finished)
        {
            // Somebody is still on the way with the rest.
            if (job.Needs.Any(n => site.Stock.Get(n.Resource) < n.Amount - Negligible))
            {
                person.Current = null;
                return;
            }

            job.Done = Math.Min(job.Done + dt, job.Seconds);
            if (!job.Finished)
            {
                return;
            }

            // The materials are now part of the site.
            site.Stock.TryTake([.. job.Needs.Select(n => n with { Amount = Math.Min(site.Stock.Get(n.Resource), n.Amount) })]);
        }

        person.Assignments.RemoveAll(a => a.Id == repairing.Assignment);
        person.Current = null;
    }

    /// <summary>What is still to be fetched, counting what others are already bringing.</summary>
    private double Missing(Person person, Site site, ResourceAmount need)
    {
        var coming = world.People.Values
            .Where(p => p != person && p.Current is Repairing other && other.Site == site.Id)
            .Sum(p => p.Cargo.Get(need.Resource));
        return need.Amount - site.Stock.Get(need.Resource) - coming;
    }
}
