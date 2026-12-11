using System.Numerics;
using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

/// <summary>Moves people along their paths. Does not decide where to go.</summary>
public sealed class MovementSystem(World world) : IMovementSystem
{
    public void Step(float dt)
    {
        foreach (var person in world.People.Values)
        {
            // The badly hurt limp.
            Move(person, person.Speed * person.Pace * (person.Wounded ? 0.6f : 1) * dt);
        }
    }

    private void Move(Person person, float left)
    {
        // Leftover distance carries over to the next waypoint.
        while (left > 0 && person.Path.TryPeek(out var target))
        {
            var distance = Vector2.Distance(person.Position, target);
            if (distance <= left)
            {
                person.Position = target;
                person.Path.Dequeue();
            }
            else
            {
                person.Position += (target - person.Position) / distance * left;
            }

            left -= distance;
        }
    }
}
