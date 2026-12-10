using Kvartal.Sim.Model;

namespace Kvartal.Sandbox;

/// <summary>Stand-in for consumption: headquarters slowly lose water, so there is a reason to haul.</summary>
public sealed class ThirstSystem(World world) : IThirstSystem
{
    private const double LitersPerSecond = 0.25;

    public void Step(float dt)
    {
        foreach (var site in world.Sites.Values.Where(s => s.IsHeadquarters))
        {
            var amount = Math.Min(site.Stock.Get(WaterDemo.Water), LitersPerSecond * dt);
            site.Stock.TryTake([new ResourceAmount(WaterDemo.Water, amount)]);
        }
    }
}
