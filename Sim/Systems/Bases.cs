using System.Numerics;
using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

public interface IBases
{
    /// <returns>The person's nearest headquarters or lair, if they have one.</returns>
    Site? Nearest(Person person);

    bool IsHome(Person person);
}

public sealed class Bases(World world) : IBases
{
    private const float Radius = 10;

    public Site? Nearest(Person person) => world.Sites.Values
        .Where(s => (s.IsHeadquarters || s.Kind == "lair") && s.Owner == person.Owner)
        .MinBy(s => Vector2.DistanceSquared(s.Position, person.Position));

    public bool IsHome(Person person) =>
        Nearest(person) is { } home && Vector2.Distance(home.Position, person.Position) <= Radius;
}
