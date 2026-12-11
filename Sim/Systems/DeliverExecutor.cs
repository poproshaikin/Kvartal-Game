using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

public sealed class DeliverExecutor(World world, INavigator navigator, IInfluenceSystem influence, ILoadCalculator loads)
    : IWorkExecutor
{
    // Amounts are fractional, so "all delivered" needs a tolerance.
    private const double Negligible = 1e-6;

    public bool Handles(Work work) => work is Deliver;

    public bool Handles(Activity activity) => activity is Delivering;

    public float DistanceTo(Person person, Work work) =>
        Source(person, (Deliver)work) is { } source
            ? Vector2.Distance(person.Position, source.Position)
            : float.MaxValue;

    public IdleReason? TryStart(Person person, Assignment assignment)
    {
        var order = (Deliver)assignment.Work;
        var to = world.Sites[order.To];
        if (to.Stock.Room(order.Resource) <= 0)
        {
            return IdleReason.NoRoom;
        }

        // Already holding some: bring it straight away.
        if (person.Cargo.Get(order.Resource) > 0)
        {
            if (!navigator.TrySend(person, to.Position))
            {
                return IdleReason.NoPath;
            }

            // The source does not matter on the way to the destination.
            person.Current = new Delivering(assignment.Id, order.To, order.To, order.Resource, HaulStage.ToDestination);
            return null;
        }

        if (Source(person, order) is not { } source)
        {
            return IdleReason.SourceEmpty;
        }

        if (!navigator.TrySend(person, source.Position))
        {
            return IdleReason.NoPath;
        }

        person.Current = new Delivering(assignment.Id, source.Id, order.To, order.Resource, HaulStage.ToSource);
        return null;
    }

    public void Step(Person person, float dt)
    {
        // Still walking.
        if (person.Path.Count > 0)
        {
            return;
        }

        var trip = (Delivering)person.Current!;
        if (trip.Stage == HaulStage.ToSource)
        {
            Load(person, trip);
        }
        else
        {
            Unload(person, trip);
        }
    }

    public void Cancel(Person person, Assignment removed)
    {
        // A loaded carrier delivers first.
        if (person.Current is Delivering { Stage: HaulStage.ToSource } trip && trip.Assignment == removed.Id)
        {
            person.Current = null;
            person.Path.Clear();
        }
    }

    private void Load(Person person, Delivering trip)
    {
        var source = world.Sites[trip.From];
        var left = Find(person, trip.Assignment) is { Work: Deliver order } ? order.Amount : 0;
        var amount = Math.Min(Math.Min(source.Stock.Get(trip.Resource), loads.Room(person, trip.Resource)), left);
        var load = new ResourceAmount(trip.Resource, amount);
        if (amount <= 0 || !source.Stock.TryTake([load]))
        {
            person.Current = null;
            return;
        }

        influence.Taken(source.Id, person.Owner, trip.Resource, amount);
        person.Cargo.Add(load);
        if (!navigator.TrySend(person, world.Sites[trip.To].Position))
        {
            person.Current = null;
            return;
        }

        person.Current = trip with { Stage = HaulStage.ToDestination };
    }

    private void Unload(Person person, Delivering trip)
    {
        var cargo = new ResourceAmount(trip.Resource, person.Cargo.Get(trip.Resource));
        // What does not fit stays in hands.
        var added = world.Sites[trip.To].Stock.Add(cargo);
        influence.Delivered(trip.To, person.Owner, trip.Resource, added);
        person.Cargo.TryTake([cargo with { Amount = added }]);
        person.Current = null;

        // The order may have been taken away while the load was on the way.
        if (Find(person, trip.Assignment) is not { Work: Deliver order } assignment)
        {
            return;
        }

        var index = person.Assignments.IndexOf(assignment);
        var left = order.Amount - added;
        if (left <= Negligible)
        {
            person.Assignments.RemoveAt(index);
        }
        else
        {
            person.Assignments[index] = assignment with { Work = order with { Amount = left } };
        }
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
