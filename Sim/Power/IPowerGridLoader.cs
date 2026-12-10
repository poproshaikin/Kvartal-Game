using Kvartal.Sim.Model;
using Kvartal.Sim.Quarters;

namespace Kvartal.Sim.Power;

public interface IPowerGridLoader
{
    /// <summary>The substations of a map, all broken, each with the quarters closest to it.</summary>
    IReadOnlyList<Substation> Load(Stream map, IReadOnlyList<Quarter> quarters, double repairSeconds);
}
