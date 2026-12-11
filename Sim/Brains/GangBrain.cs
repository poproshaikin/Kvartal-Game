using System.Numerics;
using Kvartal.Sim.Commands;
using Kvartal.Sim.Model;
using Kvartal.Sim.Systems;

namespace Kvartal.Sim.Brains;

/// <param name="Sight">How far a member notices somebody, meters. Walls do not hide anyone yet.</param>
/// <param name="Support">The victim's people this close count as defenders, meters.</param>
/// <param name="ThinkSeconds">How often it looks around.</param>
public sealed record GangRules(float Sight, float Support, double ThinkSeconds);

/// <summary>One gang: its free members all go after the nearest loaded stranger who is not well defended.</summary>
public sealed class GangBrain(World world, ICommandHandler commands, IBases bases, PlayerId gang, GangRules rules)
    : IBrain
{
    private const double Negligible = 1e-6;

    private double _since;

    public void Think(float dt)
    {
        _since += dt;
        if (_since < rules.ThinkSeconds)
        {
            return;
        }

        _since = 0;

        var free = world.People.Values
            .Where(p => p.Owner == gang && !p.Wounded && p.Assignments.Count == 0 && p.Current is null)
            .ToList();
        if (free.Count == 0 || Prey(free) is not { } victim)
        {
            return;
        }

        foreach (var member in free)
        {
            commands.Handle(new Assign(gang, member.Id, new Rob(victim.Id), 1));
        }
    }

    private Person? Prey(List<Person> free) => world.People.Values
        .Where(p => p.Owner is { } owner && owner != gang && p.Cargo.Amounts.Values.Sum() > Negligible && !bases.IsHome(p))
        .Select(p => (Person: p, Distance: free.Min(m => Vector2.Distance(m.Position, p.Position))))
        .Where(x => x.Distance <= rules.Sight && Defenders(x.Person) < free.Count)
        .OrderBy(x => x.Distance)
        .Select(x => x.Person)
        .FirstOrDefault();

    /// <summary>The victim and their own people close by.</summary>
    private int Defenders(Person victim) => world.People.Values.Count(
        p => p.Owner == victim.Owner && Vector2.Distance(p.Position, victim.Position) <= rules.Support);
}
