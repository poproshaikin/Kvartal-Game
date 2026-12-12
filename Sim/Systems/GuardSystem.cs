using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

public interface IGuardSystem
{
    void Step();
}

/// <summary>
/// Those told to fight, and not busy, go for a robber they notice: one robbing their own, or carrying off
/// what was taken from them. A scared one who is caught gives the loot back.
/// </summary>
public sealed class GuardSystem(
    World world,
    INavigator navigator,
    ILoadCalculator loads,
    IBases bases,
    IMelee melee,
    IOrders orders,
    IInterruptions interruptions,
    RobberyRules rules,
    MeleeRules fight) : IGuardSystem, IWorkExecutor
{
    private const double Negligible = 1e-6;
    private const float Notice = 25;

    // No farther from the post than this.
    private const float Leash = 80;

    public void Step()
    {
        foreach (var guard in world.People.Values)
        {
            var holding = guard.Current is Moving && guard.Path.Count == 0;
            // Between two trips someone with work to do is not free.
            var free = guard.Current is null && (guard.Assignments.Count == 0 || guard.Idle is not null);
            // At a post anyone guards, whatever they were told to do when threatened: it is the job.
            var onPost = guard.Current is Guarding && guard.Path.Count == 0;
            if (!(onPost || (guard.OnThreat == Reaction.Fight && (holding || free))) || melee.Scared(guard))
            {
                continue;
            }

            var enemy = world.People.Values
                .Where(p => Threat(p, guard) && Vector2.Distance(p.Position, guard.Position) <= Notice)
                .MinBy(p => Vector2.DistanceSquared(p.Position, guard.Position));
            if (enemy is null)
            {
                continue;
            }

            var intercepting = new Intercepting(enemy.Id, guard.Position, holding);
            // Standing under orders is the one case where a lower urgency may take over: it returns to it after.
            if (holding)
            {
                interruptions.Start(guard, intercepting);
            }
            else if (!interruptions.TryInterrupt(guard, intercepting))
            {
                continue;
            }

            guard.Pace = rules.ChasePace;
        }
    }

    public bool Handles(Work work) => false;

    public bool Handles(Activity activity) => activity is Intercepting;

    public float DistanceTo(Person person, Work work) => float.MaxValue;

    public IdleReason? TryStart(Person person, Assignment assignment) => IdleReason.NoAssignments;

    public void Cancel(Person person, Assignment removed)
    {
    }

    public void Step(Person guard, float dt)
    {
        var intercepting = (Intercepting)guard.Current!;
        if (!world.People.TryGetValue(intercepting.Target, out var enemy)
            || !Threat(enemy, guard)
            || melee.Scared(guard)
            || Vector2.Distance(guard.Position, intercepting.Post) > Leash)
        {
            Return(guard, intercepting);
            return;
        }

        if (Vector2.Distance(guard.Position, enemy.Position) <= fight.Reach && melee.Scared(enemy))
        {
            TakeBack(guard, enemy);
            // Someone with nothing left to carry off is left to go.
            if (enemy.Cargo.Amounts.Values.Sum() <= Negligible)
            {
                Return(guard, intercepting);
                return;
            }
        }

        orders.Alarm(enemy);
        melee.Attack(guard, enemy, dt);
    }

    private bool Threat(Person other, Person guard)
    {
        if (other.Owner == guard.Owner)
        {
            return false;
        }

        if (other.Current is Robbing robbing)
        {
            return world.People.TryGetValue(robbing.Victim, out var victim) && victim.Owner == guard.Owner;
        }

        return other.Looted == guard.Owner && other.Cargo.Amounts.Values.Sum() > Negligible;
    }

    private void TakeBack(Person guard, Person thief)
    {
        if (thief.Looted != guard.Owner)
        {
            return;
        }

        foreach (var (resource, amount) in thief.Cargo.Amounts.ToList())
        {
            var back = new ResourceAmount(resource, Math.Min(amount, loads.Room(guard, resource)));
            if (back.Amount <= Negligible || !thief.Cargo.TryTake([back]))
            {
                continue;
            }

            guard.Cargo.Add(back);
            if (bases.Nearest(guard) is { } home)
            {
                var order = new Deliver(null, home.Id, resource, back.Amount);
                guard.Assignments.Add(new Assignment(new AssignmentId(++world.LastAssignmentId), order, 1));
            }
        }
    }

    private void Return(Person guard, Intercepting intercepting)
    {
        guard.Path.Clear();
        guard.Pace = 1;
        guard.Current = intercepting.Holding ? new Moving() : null;
        if (Vector2.Distance(guard.Position, intercepting.Post) <= Notice
            || !navigator.TrySend(guard, intercepting.Post))
        {
            guard.Path.Enqueue(intercepting.Post);
        }
    }
}
