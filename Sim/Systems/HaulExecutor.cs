using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

public sealed class HaulExecutor(World world, INavigator navigator, IInfluenceSystem influence, ILoadCalculator loads)
    : IWorkExecutor
{
    public bool Handles(Work work) => work is Haul;

    public bool Handles(Activity activity) => activity is Hauling;

    public float DistanceTo(Person person, Work work)
    {
        var route = world.Routes[((Haul)work).Route];
        return Vector2.Distance(person.Position, world.Sites[route.From].Position);
    }

    public IdleReason? TryStart(Person person, Assignment assignment)
    {
        var haul = (Haul)assignment.Work;
        var route = world.Routes[haul.Route];
        var from = world.Sites[route.From];
        var to = world.Sites[route.To];

        if (to.Stock.Room(haul.Resource) <= 0)
        {
            return IdleReason.NoRoom;
        }

        // Something left in hands from before goes to the destination first.
        if (person.Cargo.Get(haul.Resource) > 0)
        {
            if (!navigator.TrySend(person, to.Position))
            {
                return IdleReason.NoPath;
            }

            person.Current = new Hauling(haul, HaulStage.ToDestination);
            return null;
        }

        if (!to.Targets.TryGetValue(haul.Resource, out var target))
        {
            return IdleReason.NoTarget;
        }

        // What is already on the way counts, or everyone would rush for the same load.
        var coming = to.Stock.Get(haul.Resource) + InTransit(to.Id, haul.Resource);
        if (coming < target.Low)
        {
            target.Needed = true;
        }

        if (coming >= target.Enough)
        {
            target.Needed = false;
        }

        if (!target.Needed)
        {
            return IdleReason.EnoughStock;
        }

        if (from.Stock.Get(haul.Resource) <= 0)
        {
            return IdleReason.SourceEmpty;
        }

        if (!navigator.TrySend(person, from.Position))
        {
            return IdleReason.NoPath;
        }

        person.Current = new Hauling(haul, HaulStage.ToSource);
        return null;
    }

    public void Step(Person person, float dt)
    {
        // Still walking.
        if (person.Path.Count > 0)
        {
            return;
        }

        var hauling = (Hauling)person.Current!;
        if (hauling.Stage == HaulStage.ToSource)
        {
            Load(person, hauling);
        }
        else
        {
            Unload(person, hauling);
        }
    }

    public void Cancel(Person person, Assignment removed)
    {
        // A loaded hauler delivers first.
        // The same work may still be assigned another time.
        if (person.Current is Hauling { Stage: HaulStage.ToSource } hauling
            && hauling.Haul == removed.Work
            && person.Assignments.All(a => a.Work != removed.Work))
        {
            person.Current = null;
            person.Path.Clear();
        }
    }

    private void Load(Person person, Hauling hauling)
    {
        var resource = hauling.Haul.Resource;
        var route = world.Routes[hauling.Haul.Route];
        var from = world.Sites[route.From];

        var load = new ResourceAmount(resource, Math.Min(from.Stock.Get(resource), loads.Room(person, resource)));
        if (load.Amount <= 0 || !from.Stock.TryTake([load]))
        {
            person.Current = null;
            return;
        }

        influence.Taken(from.Id, person.Owner, resource, load.Amount);
        person.Cargo.Add(load);
        if (!navigator.TrySend(person, world.Sites[route.To].Position))
        {
            person.Current = null;
            return;
        }

        person.Current = hauling with { Stage = HaulStage.ToDestination };
    }

    private void Unload(Person person, Hauling hauling)
    {
        var resource = hauling.Haul.Resource;
        var cargo = new ResourceAmount(resource, person.Cargo.Get(resource));
        // What does not fit stays in hands.
        var to = world.Sites[world.Routes[hauling.Haul.Route].To];
        var added = to.Stock.Add(cargo);
        influence.Delivered(to.Id, person.Owner, resource, added);
        person.Cargo.TryTake([cargo with { Amount = added }]);
        person.Current = null;
    }

    private double InTransit(SiteId destination, ResourceId resource)
    {
        var total = 0.0;
        foreach (var person in world.People.Values)
        {
            if (person.Current is Hauling hauling
                && hauling.Haul.Resource == resource
                && world.Routes[hauling.Haul.Route].To == destination)
            {
                // Someone still going for the load is expected to bring a full one.
                total += hauling.Stage == HaulStage.ToSource ? loads.Room(person, resource) : person.Cargo.Get(resource);
            }

            // One-off deliveries to the same place count too.
            if (person.Current is Delivering trip && trip.Resource == resource && trip.To == destination)
            {
                total += trip.Stage == HaulStage.ToSource ? loads.Room(person, resource) : person.Cargo.Get(resource);
            }
        }

        return total;
    }
}
