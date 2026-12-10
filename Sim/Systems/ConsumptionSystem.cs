using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

/// <summary>People with an owner live off the owner's headquarters, communities off their supply points.</summary>
public sealed class ConsumptionSystem(World world, IReadOnlyList<ResourceAmount> perPersonPerDay) : IConsumptionSystem
{
    private const double SecondsPerDay = 24 * 60 * 60;

    public void Step(float dt)
    {
        foreach (var site in world.Sites.Values)
        {
            var people = Supplied(site);
            if (people == 0)
            {
                continue;
            }

            foreach (var rate in perPersonPerDay)
            {
                // Whatever is there gets used up; what running out leads to is not decided yet.
                var amount = Math.Min(site.Stock.Get(rate.Resource), rate.Amount * people * dt / SecondsPerDay);
                site.Stock.TryTake([rate with { Amount = amount }]);
            }
        }
    }

    public IReadOnlyDictionary<ResourceId, double> DaysLeft(Site site)
    {
        var people = Supplied(site);
        return people == 0
            ? new Dictionary<ResourceId, double>()
            : perPersonPerDay.ToDictionary(r => r.Resource, r => site.Stock.Get(r.Resource) / (r.Amount * people));
    }

    /// <summary>How many live off this site.</summary>
    private int Supplied(Site site)
    {
        var residents = world.Communities.Values.Where(c => c.SupplyPoint == site.Id).Sum(c => c.Residents);

        // With several headquarters the first one feeds everybody, until supply goes by distance.
        if (!site.IsHeadquarters || site.Owner is not { } owner
            || world.Sites.Values.First(s => s.IsHeadquarters && s.Owner == owner) != site)
        {
            return residents;
        }

        return residents + world.People.Values.Count(p => p.Owner == owner);
    }
}
