using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

/// <summary>
/// Takes something from one place and brings it to another. Standing hauling along a route and one-off
/// orders differ in what they ask first and in how they end, not in the carrying.
/// </summary>
public sealed class CarryExecutor(
    World world, INavigator navigator, IPlaces places, IInfluenceSystem influence, ILoadCalculator loads)
    : IWorkExecutor
{
    // Amounts are fractional, so "all delivered" needs a tolerance.
    private const double Negligible = 1e-6;

    // A vehicle farther than this from where the person arrived has been moved meanwhile, meters.
    private const float Beside = 1;

    public bool Handles(Work work) => work is Haul or Deliver or Carry;

    public bool Handles(Activity activity) => activity is Carrying;

    public float DistanceTo(Person person, Work work)
    {
        Place? from = work switch
        {
            Haul haul => new AtSite(world.Routes[haul.Route].From),
            Deliver order => Source(person, order) is { } source ? new AtSite(source.Id) : null,
            Carry order => order.From,
            _ => null,
        };
        return from is null ? float.MaxValue : Vector2.Distance(person.Position, places.Position(from));
    }

    public IdleReason? TryStart(Person person, Assignment assignment) => assignment.Work switch
    {
        Haul haul => StartHaul(person, assignment, haul),
        Deliver order => StartDeliver(person, assignment, order),
        Carry order => StartCarry(person, assignment, order),
        _ => IdleReason.NoAssignments,
    };

    public void Step(Person person, float dt)
    {
        // Still walking.
        if (person.Path.Count > 0)
        {
            return;
        }

        var carrying = (Carrying)person.Current!;
        var here = carrying.Stage == HaulStage.ToSource ? carrying.From : carrying.To;
        if (here is AtVehicle && (!Standing(here) || Vector2.Distance(person.Position, places.Position(here)) > Beside))
        {
            // Somebody moved it: start over.
            person.Current = null;
            return;
        }

        if (carrying.Stage == HaulStage.ToSource)
        {
            Load(person, carrying);
        }
        else
        {
            Unload(person, carrying);
        }
    }

    public void Cancel(Person person, Assignment removed)
    {
        // A loaded carrier delivers first.
        if (person.Current is Carrying { Stage: HaulStage.ToSource } carrying && carrying.Assignment == removed.Id)
        {
            person.Current = null;
            person.Path.Clear();
        }
    }

    private IdleReason? StartHaul(Person person, Assignment assignment, Haul haul)
    {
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
            var there = new AtSite(to.Id);
            return Begin(person, assignment, there, there, haul.Resource, HaulStage.ToDestination);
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

        return Begin(person, assignment, new AtSite(from.Id), new AtSite(to.Id), haul.Resource, HaulStage.ToSource);
    }

    private IdleReason? StartDeliver(Person person, Assignment assignment, Deliver order)
    {
        var to = world.Sites[order.To];
        if (to.Stock.Room(order.Resource) <= 0)
        {
            return IdleReason.NoRoom;
        }

        var there = new AtSite(to.Id);

        // Already holding some: bring it straight away. The source does not matter on the way to the destination.
        if (person.Cargo.Get(order.Resource) > 0)
        {
            return Begin(person, assignment, there, there, order.Resource, HaulStage.ToDestination);
        }

        if (Source(person, order) is not { } source)
        {
            return IdleReason.SourceEmpty;
        }

        return Begin(person, assignment, new AtSite(source.Id), there, order.Resource, HaulStage.ToSource);
    }

    private IdleReason? StartCarry(Person person, Assignment assignment, Carry order)
    {
        // A vehicle on the move, the person's own included, can be neither loaded nor unloaded.
        if (!Standing(order.From) || !Standing(order.To))
        {
            return IdleReason.VehicleBusy;
        }

        if (Room(order.To, order.Resource) <= 0)
        {
            return IdleReason.NoRoom;
        }

        if (person.Cargo.Get(order.Resource) > 0)
        {
            return Begin(person, assignment, order.To, order.To, order.Resource, HaulStage.ToDestination);
        }

        if (places.Stock(order.From).Get(order.Resource) <= 0)
        {
            return IdleReason.SourceEmpty;
        }

        return Begin(person, assignment, order.From, order.To, order.Resource, HaulStage.ToSource);
    }

    private IdleReason? Begin(
        Person person, Assignment assignment, Place from, Place to, ResourceId resource, HaulStage stage)
    {
        var goal = stage == HaulStage.ToSource ? from : to;
        if (!navigator.TrySend(person, places.Position(goal)))
        {
            return IdleReason.NoPath;
        }

        person.Current = new Carrying(assignment.Id, from, to, resource, stage);
        return null;
    }

    private void Load(Person person, Carrying carrying)
    {
        var source = places.Stock(carrying.From);
        var left = Find(person, carrying.Assignment) switch
        {
            { Work: Deliver order } => order.Amount,
            // Not more than the vehicle will take.
            { Work: Carry order } => Math.Min(order.Amount, Room(carrying.To, carrying.Resource)),
            { Work: Haul } => double.MaxValue,
            _ => 0,
        };
        var amount = Math.Min(Math.Min(source.Get(carrying.Resource), loads.Room(person, carrying.Resource)), left);
        var load = new ResourceAmount(carrying.Resource, amount);
        if (amount <= 0 || !source.TryTake([load]))
        {
            person.Current = null;
            return;
        }

        if (places.SiteOf(carrying.From) is { } site)
        {
            influence.Taken(site.Id, person.Owner, carrying.Resource, amount);
        }

        person.Cargo.Add(load);
        if (!navigator.TrySend(person, places.Position(carrying.To)))
        {
            person.Current = null;
            return;
        }

        person.Current = carrying with { Stage = HaulStage.ToDestination };
    }

    private void Unload(Person person, Carrying carrying)
    {
        var cargo = new ResourceAmount(carrying.Resource, person.Cargo.Get(carrying.Resource));
        var fits = Math.Min(cargo.Amount, Room(carrying.To, carrying.Resource));
        // What does not fit stays in hands.
        var added = places.Stock(carrying.To).Add(cargo with { Amount = fits });
        if (places.SiteOf(carrying.To) is { } site)
        {
            influence.Delivered(site.Id, person.Owner, carrying.Resource, added);
        }

        person.Cargo.TryTake([cargo with { Amount = added }]);
        person.Current = null;

        // A one-off order counts down; it may also have been taken away while the load was on the way.
        if (Find(person, carrying.Assignment) is not { } assignment)
        {
            return;
        }

        Work? rest = assignment.Work switch
        {
            Deliver order => order with { Amount = order.Amount - added },
            Carry order => order with { Amount = order.Amount - added },
            _ => null,
        };
        if (rest is null)
        {
            return;
        }

        var index = person.Assignments.IndexOf(assignment);
        if (rest is Deliver { Amount: <= Negligible } or Carry { Amount: <= Negligible })
        {
            person.Assignments.RemoveAt(index);
        }
        else
        {
            person.Assignments[index] = assignment with { Work = rest };
        }
    }

    // Sites limit themselves inside their stock; a vehicle is limited by what it can bear.
    private double Room(Place place, ResourceId resource) => place is AtVehicle vehicle
        ? loads.Room(world.Vehicles[vehicle.Vehicle], resource)
        : places.Stock(place).Room(resource);

    private bool Standing(Place place) =>
        place is not AtVehicle vehicle || world.DriverOf(world.Vehicles[vehicle.Vehicle]) is null;

    private double InTransit(SiteId destination, ResourceId resource)
    {
        var total = 0.0;
        foreach (var person in world.People.Values)
        {
            if (person.Current is Carrying { To: AtSite site } carrying
                && site.Site == destination && carrying.Resource == resource)
            {
                // Someone still going for the load is expected to bring a full one.
                total += carrying.Stage == HaulStage.ToSource
                    ? loads.Room(person, resource)
                    : person.Cargo.Get(resource);
            }
        }

        return total;
    }

    /// <summary>
    /// The named source, or the closest site that has the resource. A community's things are taken only when
    /// its supply point is named.
    /// </summary>
    private Site? Source(Person person, Deliver order)
    {
        if (order.From is { } id)
        {
            var named = world.Sites[id];
            return named.Stock.Get(order.Resource) > 0 ? named : null;
        }

        return world.Sites.Values
            // What was brought for a repair stays there.
            .Where(s => s.Id != order.To && !s.Broken && s.Stock.Get(order.Resource) > 0
                && (s.Owner is null || s.Owner == person.Owner)
                && world.Communities.Values.All(c => c.SupplyPoint != s.Id))
            .MinBy(s => Vector2.DistanceSquared(s.Position, person.Position));
    }

    private static Assignment? Find(Person person, AssignmentId id) => person.Assignments.Find(a => a.Id == id);
}
