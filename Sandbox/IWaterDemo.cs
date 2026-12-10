using System.Numerics;
using Kvartal.Sim.Quarters;

namespace Kvartal.Sandbox;

public interface IWaterDemo
{
    /// <summary>
    /// Adds a pump, a headquarters, a route between them and people hauling along it,
    /// plus a neighbouring community with a route to its supply point.
    /// </summary>
    void Build(Vector2 pump, Vector2 headquarters, int haulers, IReadOnlyList<Quarter> quarters);
}
