using System.Numerics;
using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

public interface IMelee
{
    /// <summary>Closes in on the target and hits it when it is time.</summary>
    void Attack(Person attacker, Person target, float dt);

    /// <summary>Hurt, or facing twice as many as stand by their side.</summary>
    bool Scared(Person person);
}

public sealed class Melee(World world, MeleeRules rules, Random random) : IMelee
{
    public void Attack(Person attacker, Person target, float dt)
    {
        attacker.Path.Clear();
        attacker.StrikeIn -= dt;
        if (Vector2.Distance(attacker.Position, target.Position) > rules.Reach)
        {
            attacker.Path.Enqueue(target.Position);
            return;
        }

        if (attacker.StrikeIn > 0 || attacker.Health <= 0)
        {
            return;
        }

        attacker.StrikeIn = rules.Interval;
        if (random.NextDouble() < rules.HitChance)
        {
            target.Health -= rules.Damage;
        }
    }

    public bool Scared(Person person)
    {
        if (person.Wounded)
        {
            return true;
        }

        var friends = 0;
        var strangers = 0;
        foreach (var other in world.People.Values)
        {
            if (other.Owner is null || Vector2.Distance(other.Position, person.Position) > rules.Support)
            {
                continue;
            }

            if (other.Owner == person.Owner)
            {
                friends++;
            }
            else
            {
                strangers++;
            }
        }

        return strangers >= 2 * friends;
    }
}
