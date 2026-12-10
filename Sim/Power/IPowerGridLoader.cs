using Kvartal.Sim.Model;
using Kvartal.Sim.Quarters;

namespace Kvartal.Sim.Power;

public interface IPowerGridLoader
{
    /// <summary>The substations of a map as broken sites, each powering the quarters closest to it.</summary>
    IReadOnlyList<Site> Load(Stream map, IReadOnlyList<Quarter> quarters, IReadOnlyList<ResourceAmount> needs, double repairSeconds);
}
