using System.Numerics;

namespace Kvartal.Sim.Streets;

public interface IStreetLocator
{
    /// <summary>The street node closest to a point.</summary>
    int Nearest(Vector2 position);
}
