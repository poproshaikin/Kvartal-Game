using System.Numerics;

namespace Kvartal.Sim.PathFinding;

public interface IReachCalculator
{
    /// <summary>Street nodes that can be walked to from a point within the limit.</summary>
    /// <returns>Node index to the seconds it takes.</returns>
    IReadOnlyDictionary<int, float> Reach(Vector2 from, float limitSeconds);
}
