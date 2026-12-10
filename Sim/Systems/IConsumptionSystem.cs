using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

public interface IConsumptionSystem
{
    /// <param name="dt">Game seconds.</param>
    void Step(float dt);

    /// <summary>How long the stock of a headquarters lasts, by resource. Empty for other sites.</summary>
    IReadOnlyDictionary<ResourceId, double> DaysLeft(Site site);
}
