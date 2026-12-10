using System.Numerics;

namespace Kvartal.Sim.Quarters;

/// <summary>A quarter as the map describes it; Position is a point inside it.</summary>
public sealed record Quarter(int Id, Vector2 Position, int Residents);

public interface IQuarterLoader
{
    IReadOnlyList<Quarter> Load(Stream map);
}
