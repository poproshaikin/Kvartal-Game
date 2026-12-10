namespace Kvartal.Sim.Snapshots;

/// <summary>The streets a headquarters supplies, as pieces to draw: x1, y1, x2, y2 for each.</summary>
public sealed record SupplyArea(int Site, IReadOnlyList<float> Segments);

public interface ISupplyAreaBuilder
{
    IReadOnlyList<SupplyArea> Build();
}
