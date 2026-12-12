using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

public interface IHealthSystem
{
    void Step(float dt);
}

/// <summary>Death, healing at home, and sending the badly hurt there.</summary>
public sealed class HealthSystem(World world, INavigator navigator, IBases bases, IInterruptions interruptions)
    : IHealthSystem
{
    private const double HealedPerSecond = 10.0 / 3600;

    public void Step(float dt)
    {
        foreach (var person in world.People.Values)
        {
            if (person.Health <= 0)
            {
                // Removing while enumerating a dictionary is allowed.
                Die(person);
                continue;
            }

            if (person.Health >= Person.FullHealth)
            {
                continue;
            }

            if (bases.IsHome(person))
            {
                person.Health = Math.Min(Person.FullHealth, person.Health + HealedPerSecond * dt);
            }

            if (bases.Nearest(person) is not { } home)
            {
                continue;
            }

            // Work is dropped at once; a fight, a flight or an order in progress goes its own way.
            if (person.Wounded && interruptions.TryInterrupt(person, new Recovering()))
            {
                Leave(person);
                if (!navigator.TrySend(person, home.Position))
                {
                    person.Current = null;
                }
            }

            if (person.Current is Recovering && bases.IsHome(person))
            {
                Unload(person, home);
            }
        }
    }

    // A vehicle stands where it is, with everything it holds.
    private static void Leave(Person person)
    {
        if (person.Driving is { } vehicle)
        {
            vehicle.Leaving = false;
            person.Driving = null;
        }
    }

    // What was carried in the hands goes to the stock, and the player decides what to do with it.
    private static void Unload(Person person, Site home)
    {
        foreach (var (resource, amount) in person.Hands.Amounts.ToList())
        {
            if (person.Hands.TryTake([new ResourceAmount(resource, amount)]))
            {
                home.Stock.Add(new ResourceAmount(resource, amount));
            }
        }
    }

    // What they carried stays on the ground, by the body.
    private void Die(Person person)
    {
        var body = new Site
        {
            Id = new SiteId(world.Sites.Keys.Max(id => id.Value) + 1),
            Kind = "body",
            Position = person.Position,
        };
        foreach (var (resource, amount) in person.Hands.Amounts)
        {
            body.Stock.Add(new ResourceAmount(resource, amount));
        }

        world.Sites.Add(body.Id, body);
        Leave(person);
        world.People.Remove(person.Id);
    }
}
