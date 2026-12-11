using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

/// <summary>
/// Catching up, threatening, taking. The victim reacts as told: gives, runs home, or fights together with
/// whoever stands by.
/// </summary>
public sealed class RobExecutor(
    World world,
    INavigator navigator,
    ILoadCalculator loads,
    IBases bases,
    IMelee melee,
    RobberyRules rules,
    MeleeRules fight) : IWorkExecutor
{
    private const double Negligible = 1e-6;
    private const float StraightAt = 30;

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
        person.Current = new Robbing(assignment.Id, victimId, 0);
        return null;
    }

    public void Step(Person robber, float dt)
    {
        var robbing = (Robbing)robber.Current!;
        if (melee.Scared(robber))
        {
            Retreat(robber, robbing);
            return;
        }

        // Whoever fights back is dealt with first.
        var opponent = world.People.Values
            .Where(p => p.Current is Fighting or Attacking or Intercepting && p.Owner != robber.Owner
                        && Vector2.Distance(p.Position, robber.Position) <= fight.Support)
            .MinBy(p => Vector2.DistanceSquared(p.Position, robber.Position));
        if (opponent is not null)
        {
            melee.Attack(robber, opponent, dt);
            return;
        }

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

        var wantsToRun = victim.OnThreat == Reaction.Flee
                         || (victim.OnThreat == Reaction.Fight && melee.Scared(victim));
        if (distance <= rules.Alarm && wantsToRun && victim.Current is not (Fleeing or Threatened or Recovering or Moving))
        {
            Run(victim, robber);
        }

        if (distance > rules.Reach)
        {
            if (distance <= StraightAt)
            {
                // Close enough to leave the streets and go right at them.
                robber.Path.Clear();
                robber.Path.Enqueue(victim.Position);
            }
            // A new route only when they have left where this one leads: searching all the time
            // sends the walker back and forth between street nodes.
            else if (robber.Path.Count == 0 || Vector2.Distance(robber.Path.Last(), victim.Position) > StraightAt)
            {
                navigator.TrySend(robber, victim.Position);
            }

            robber.Current = robbing with { Threatening = 0 };
            return;
        }

        robber.Path.Clear();
        // Someone under orders keeps to them: loses the load, but is not stopped.
        if (victim.Current is not (Threatened or Moving))
        {
            Stop(victim, new Threatened(robber.Id));
        }

        var threatening = robbing.Threatening + dt;
        if (threatening < rules.ThreatSeconds)
        {
            robber.Current = robbing with { Threatening = threatening };
            return;
        }

        Resist(victim);
        if (victim.Current is Fighting)
        {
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

    /// <summary>The threat is over: those who were told to fight, and dare to, start.</summary>
    private void Resist(Person victim)
    {
        var defenders = world.People.Values
            .Where(p => p.Owner == victim.Owner && (p.OnThreat == Reaction.Fight || p.Current is Guarding)
                        && p.Current is not (Fighting or Moving or Attacking or Intercepting)
                        && Vector2.Distance(p.Position, victim.Position) <= fight.Support && !melee.Scared(p))
            .ToList();
        foreach (var defender in defenders)
        {
            Stop(defender, new Fighting());
        }
    }

    /// <summary>Something to take, and not yet safe at home.</summary>
    private bool Worth(Person victim) => victim.Cargo.Amounts.Values.Sum() > Negligible && !bases.IsHome(victim);

    private void Run(Person victim, Person robber)
    {
        if (bases.Nearest(victim) is not { } home)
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

        var lair = bases.Nearest(robber);
        foreach (var (resource, amount) in victim.Cargo.Amounts.ToList())
        {
            var taken = new ResourceAmount(resource, Math.Min(amount, loads.Room(robber, resource)));
            if (taken.Amount <= Negligible || !victim.Cargo.TryTake([taken]))
            {
                continue;
            }

            robber.Cargo.Add(taken);
            robber.Looted = victim.Owner;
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
        if (bases.Nearest(robber) is { } lair)
        {
            navigator.TrySend(robber, lair.Position);
        }
    }

    private void Retreat(Person robber, Robbing robbing)
    {
        Finish(robber, robbing);
        if (bases.Nearest(robber) is { } lair && navigator.TrySend(robber, lair.Position))
        {
            robber.Pace = rules.FleePace;
            robber.Current = new Fleeing(null);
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
