using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

/// <summary>Being in danger: held, running, fighting back, lying down hurt. Nobody orders it, so no work.</summary>
public sealed class EscapeExecutor(
    World world,
    INavigator navigator,
    IBases bases,
    IMelee melee,
    RobberyRules rules,
    MeleeRules fight) : IWorkExecutor
{
    public bool Handles(Work work) => false;

    public bool Handles(Activity activity) => activity is Threatened or Fleeing or Fighting or Recovering;

    public float DistanceTo(Person person, Work work) => float.MaxValue;

    public IdleReason? TryStart(Person person, Assignment assignment) => IdleReason.NoAssignments;

    public void Cancel(Person person, Assignment removed)
    {
    }

    public void Step(Person person, float dt)
    {
        switch (person.Current)
        {
            case Threatened threatened:
                if (!StillAfter(threatened.By, person))
                {
                    Calm(person);
                }

                break;
            case Fleeing fleeing:
                if (person.Path.Count == 0 || (fleeing.From is { } from && !StillAfter(from, person)))
                {
                    Calm(person);
                }

                break;
            case Fighting:
                Fight(person, dt);
                break;
            case Recovering:
                if (person.Health >= Person.FullHealth)
                {
                    Calm(person);
                }

                break;
        }
    }

    private void Fight(Person person, float dt)
    {
        var enemy = world.People.Values
            .Where(p => p.Current is Robbing or Attacking or Intercepting && p.Owner != person.Owner
                        && Vector2.Distance(p.Position, person.Position) <= fight.Support)
            .MinBy(p => Vector2.DistanceSquared(p.Position, person.Position));
        if (enemy is null)
        {
            Calm(person);
            return;
        }

        if (!melee.Scared(person))
        {
            melee.Attack(person, enemy, dt);
            return;
        }

        // Tries to get away; whoever catches up is given the load.
        Calm(person);
        if (bases.Nearest(person) is { } home && navigator.TrySend(person, home.Position))
        {
            person.Pace = rules.FleePace;
            person.Current = new Fleeing(enemy.Id);
        }
    }

    private bool StillAfter(PersonId pursuer, Person victim) =>
        world.People.TryGetValue(pursuer, out var other)
        && other.Current switch
        {
            Robbing robbing => robbing.Victim == victim.Id,
            Attacking attacking => attacking.Target == victim.Id,
            Intercepting intercepting => intercepting.Target == victim.Id,
            _ => false,
        };

    private static void Calm(Person person)
    {
        person.Path.Clear();
        person.Pace = 1;
        person.Current = null;
    }
}
