using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

public interface IHealthSystem
{
    void Step(float dt);
}

/// <summary>Death, healing at home, and sending the badly hurt there.</summary>
public sealed class HealthSystem(World world, INavigator navigator, IBases bases) : IHealthSystem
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

            // Only when free: a fight or a flight in progress goes its own way.
            if (person.Wounded && person.Current is null && bases.Nearest(person) is { } home
                && navigator.TrySend(person, home.Position))
            {
                person.Pace = 1;
                person.Idle = null;
                person.Current = new Recovering();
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
        foreach (var (resource, amount) in person.Cargo.Amounts)
        {
            body.Stock.Add(new ResourceAmount(resource, amount));
        }

        world.Sites.Add(body.Id, body);

        foreach (var vehicle in world.Vehicles.Values.Where(v => v.Holder == person.Id))
        {
            vehicle.Holder = null;
            vehicle.Leaving = false;
        }

        world.People.Remove(person.Id);
    }
}
