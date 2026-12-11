using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

/// <summary>
/// Catching up, threatening, taking. The victim reacts as told: stands and gives, or runs home with the load.
/// </summary>
public sealed class RobExecutor(World world, INavigator navigator, ILoadCalculator loads, RobberyRules rules)
    : IWorkExecutor
{
    private const double Negligible = 1e-6;
    private const double RepathSeconds = 5;
    private const float StraightAt = 30;

    // Whoever got this close to their headquarters is safe.
    private const float Refuge = 10;

    public bool Handles(Work work) => work is Rob;

    public bool Handles(Activity activity) => activity is Robbing;

    public float DistanceTo(Person person, Work work) =>
        world.People.TryGetValue(((Rob)work).Victim, out var victim)
            ? Vector2.Distance(person.Position, victim.Position)
            : float.MaxValue;

    public IdleReason? TryStart(Person person, Assignment assignment)
    {
        var victimId = ((Rob)assignment.Work).Victim;
        if (!world.People.TryGetValue(victimId, out var victim) || !Worth(victim))
        {
            person.Assignments.Remove(assignment);
            return IdleReason.NoAssignments;
        }

        if (!navigator.TrySend(person, victim.Position))
        {
            person.Assignments.Remove(assignment);
            return IdleReason.NoPath;
        }

        person.Pace = rules.ChasePace;
        person.Current = new Robbing(assignment.Id, victimId, 0, RepathSeconds);
        return null;
    }

    public void Step(Person robber, float dt)
    {
        var robbing = (Robbing)robber.Current!;
        if (!world.People.TryGetValue(robbing.Victim, out var victim) || !Worth(victim))
        {
            GiveUp(robber, robbing);
            return;
        }

        var distance = Vector2.Distance(robber.Position, victim.Position);
        if (distance > rules.Chase)
        {
            GiveUp(robber, robbing);
            return;
        }

        if (distance <= rules.Alarm && victim.OnThreat == Reaction.Flee && victim.Current is not (Fleeing or Threatened))
        {
            Run(victim, robber);
        }

        if (distance > rules.Reach)
        {
            var left = robbing.RepathIn - dt;
            if (distance <= StraightAt)
            {
                // Close enough to leave the streets and go right at them.
                robber.Path.Clear();
                robber.Path.Enqueue(victim.Position);
            }
            else if (left <= 0)
            {
                navigator.TrySend(robber, victim.Position);
                left = RepathSeconds;
            }

            robber.Current = robbing with { Threatening = 0, RepathIn = left };
            return;
        }

        robber.Path.Clear();
        if (victim.Current is not Threatened)
        {
            Stop(victim, new Threatened(robber.Id));
        }

        var threatening = robbing.Threatening + dt;
        if (threatening < rules.ThreatSeconds)
        {
            robber.Current = robbing with { Threatening = threatening };
            return;
        }

        Take(robber, victim);
        Finish(robber, robbing);
    }

    public void Cancel(Person person, Assignment removed)
    {
        if (person.Current is Robbing robbing && robbing.Assignment == removed.Id)
        {
            Finish(person, robbing);
        }
    }

    /// <summary>Something to take, and not yet safe at home.</summary>
    private bool Worth(Person victim) =>
        victim.Cargo.Amounts.Values.Sum() > Negligible
        && (Home(victim) is not { } home || Vector2.Distance(victim.Position, home.Position) > Refuge);

    private Site? Home(Person person) => world.Sites.Values
        .Where(s => s.IsHeadquarters && s.Owner == person.Owner)
        .MinBy(s => Vector2.DistanceSquared(s.Position, person.Position));

    private void Run(Person victim, Person robber)
    {
        if (Home(victim) is not { } home)
        {
            return;
        }

        Stop(victim, new Fleeing(robber.Id));
        if (navigator.TrySend(victim, home.Position))
        {
            victim.Pace = rules.FleePace;
        }
    }

    // Whatever the victim was doing is dropped; what is in their hands stays there.
    private static void Stop(Person victim, Activity instead)
    {
        victim.Path.Clear();
        victim.Pace = 1;
        victim.Idle = null;
        victim.Current = instead;
    }

    private void Take(Person robber, Person victim)
    {
        var cart = world.Vehicles.Values.FirstOrDefault(v => v.Holder == victim.Id);
        if (cart is not null && world.Vehicles.Values.All(v => v.Holder != robber.Id))
        {
            cart.Holder = robber.Id;
            // Left at the lair once unloaded.
            cart.Leaving = true;
        }

        var lair = world.Sites.Values
            .Where(s => s.Kind == "lair" && s.Owner == robber.Owner)
            .MinBy(s => Vector2.DistanceSquared(s.Position, robber.Position));

        foreach (var (resource, amount) in victim.Cargo.Amounts.ToList())
        {
            var taken = new ResourceAmount(resource, Math.Min(amount, loads.Room(robber, resource)));
            if (taken.Amount <= Negligible || !victim.Cargo.TryTake([taken]))
            {
                continue;
            }

            robber.Cargo.Add(taken);
            if (lair is not null)
            {
                // The loot is carried home like any other delivery.
                var order = new Deliver(null, lair.Id, resource, taken.Amount);
                robber.Assignments.Add(new Assignment(new AssignmentId(++world.LastAssignmentId), order, 1));
            }
        }
    }

    private void GiveUp(Person robber, Robbing robbing)
    {
        Finish(robber, robbing);

        // Back to the lair, unless something else comes up on the way.
        var lair = world.Sites.Values.FirstOrDefault(s => s.Kind == "lair" && s.Owner == robber.Owner);
        if (lair is not null)
        {
            navigator.TrySend(robber, lair.Position);
        }
    }

    private static void Finish(Person robber, Robbing robbing)
    {
        robber.Assignments.RemoveAll(a => a.Id == robbing.Assignment);
        robber.Path.Clear();
        robber.Pace = 1;
        robber.Current = null;
    }
}
