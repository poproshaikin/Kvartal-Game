using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

/// <param name="perPersonPerDay">The needs of one resident, the measure of how big a delivery is.</param>
public sealed class InfluenceSystem(World world, IReadOnlyList<ResourceAmount> perPersonPerDay) : IInfluenceSystem
{
    private const double SecondsPerDay = 24 * 60 * 60;

    // Bringing a community one day of what it needs.
    private const double PointsPerDaySupplied = 10;
    private const double KeptPerDay = 0.95;

    private static readonly Dictionary<ResourceId, DeedKind> SupplyDeeds = new()
    {
        [new ResourceId("water")] = DeedKind.SuppliedWater,
    };

    public void Remember(Community community, PlayerId by, DeedKind kind, double points) =>
        community.Memory[(by, kind)] = community.Memory.GetValueOrDefault((by, kind)) + points;

    public void Delivered(SiteId site, PlayerId? by, ResourceId resource, double amount)
    {
        if (SupplyDeeds.TryGetValue(resource, out var kind))
        {
            Moved(site, by, kind, resource, amount);
        }
    }

    public void Taken(SiteId site, PlayerId? by, ResourceId resource, double amount) =>
        Moved(site, by, DeedKind.Took, resource, -amount);

    // Positive amounts were brought, negative ones taken away.
    private void Moved(SiteId site, PlayerId? by, DeedKind kind, ResourceId resource, double amount)
    {
        // Things nobody consumes (valuables, weapons) will need a worth of their own.
        var daily = perPersonPerDay.Where(r => r.Resource == resource).Sum(r => r.Amount);
        if (by is not { } player || daily <= 0)
        {
            return;
        }

        foreach (var community in world.Communities.Values.Where(c => c.SupplyPoint == site && c.Residents > 0))
        {
            Remember(community, player, kind, PointsPerDaySupplied * amount / (daily * community.Residents));
        }
    }

    public double Of(Community community, PlayerId player) =>
        Math.Clamp(community.Memory.Where(m => m.Key.Player == player).Sum(m => m.Value), 0, 100);

    public void Step(float dt)
    {
        var kept = Math.Pow(KeptPerDay, dt / SecondsPerDay);
        foreach (var community in world.Communities.Values)
        {
            foreach (var key in community.Memory.Keys)
            {
                community.Memory[key] *= kept;
            }
        }
    }
}
