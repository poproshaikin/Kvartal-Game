using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

public interface IOrders
{
    void MoveTo(IReadOnlyList<Person> people, Vector2 point);

    void Attack(IReadOnlyList<Person> people, Person target);

    /// <summary>Everyone runs home and stays there.</summary>
    void RunAway(IReadOnlyList<Person> people);

    void Release(IReadOnlyList<Person> people);

    /// <summary>Somebody is going for this one: they and theirs nearby fight back or run.</summary>
    void Alarm(Person target);
}

/// <summary>Gives direct orders and carries them out.</summary>
public sealed class OrderExecutor(
    World world,
    INavigator navigator,
    IBases bases,
    IMelee melee,
    IInterruptions interruptions,
    RobberyRules rules,
    MeleeRules fight) : IWorkExecutor, IOrders
{
    // Closer than this people go straight, not by the streets.
    private const float StraightAt = 30;

    // So that a group does not end up on one spot.
    private const float Spread = 2;

    public bool Handles(Work work) => false;

    public bool Handles(Activity activity) => activity is Moving or Attacking;

    public float DistanceTo(Person person, Work work) => float.MaxValue;

    public IdleReason? TryStart(Person person, Assignment assignment) => IdleReason.NoAssignments;

    public void Cancel(Person person, Assignment removed)
    {
    }

    public void MoveTo(IReadOnlyList<Person> people, Vector2 point)
    {
        for (var i = 0; i < people.Count; i++)
        {
            var angle = MathF.Tau * i / people.Count;
            var offset = people.Count == 1 ? Vector2.Zero : new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Spread;
            Go(people[i], point + offset);
        }
    }

    public void Attack(IReadOnlyList<Person> people, Person target)
    {
        foreach (var person in people)
        {
            Begin(person, new Attacking(target.Id), rules.ChasePace);
        }
    }

    public void RunAway(IReadOnlyList<Person> people)
    {
        foreach (var person in people)
        {
            if (bases.Nearest(person) is { } home)
            {
                Go(person, home.Position);
            }
        }
    }

    public void Release(IReadOnlyList<Person> people)
    {
        foreach (var person in people.Where(p => p.Current is Moving or Attacking or Intercepting))
        {
            person.Path.Clear();
            person.Pace = 1;
            person.Current = null;
        }
    }

    public void Step(Person person, float dt)
    {
        // Someone who has arrived just stands.
        if (person.Current is not Attacking attacking)
        {
            return;
        }

        if (!world.People.TryGetValue(attacking.Target, out var target))
        {
            Begin(person, new Moving(), 1);
            return;
        }

        var distance = Vector2.Distance(person.Position, target.Position);
        if (distance <= fight.Support)
        {
            Alarm(target);
        }

        if (distance <= StraightAt)
        {
            melee.Attack(person, target, dt);
            return;
        }

        // Searching again only when the target has left where the route leads.
        if (person.Path.Count == 0 || Vector2.Distance(person.Path.Last(), target.Position) > StraightAt)
        {
            navigator.TrySend(person, target.Position);
        }
    }

    private void Go(Person person, Vector2 point)
    {
        Begin(person, new Moving(), rules.FleePace);
        if (Vector2.Distance(person.Position, point) <= StraightAt || !navigator.TrySend(person, point))
        {
            person.Path.Enqueue(point);
        }
    }

    // Orders override anything, including earlier orders.
    private void Begin(Person person, Activity activity, float pace)
    {
        interruptions.Start(person, activity);
        person.Pace = pace;
    }

    public void Alarm(Person target)
    {
        var side = world.People.Values
            .Where(p => p.Owner == target.Owner && Vector2.Distance(p.Position, target.Position) <= fight.Support)
            .ToList();
        foreach (var person in side)
        {
            if ((person.OnThreat == Reaction.Fight || person.Current is Guarding) && !melee.Scared(person))
            {
                interruptions.TryInterrupt(person, new Fighting());
            }
            else if (bases.Nearest(person) is { } home && interruptions.TryInterrupt(person, new Fleeing(null)))
            {
                navigator.TrySend(person, home.Position);
                person.Pace = rules.FleePace;
            }
        }
    }
}
