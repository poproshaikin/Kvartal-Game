using System.Numerics;

namespace Kvartal.Sim.Model;

/// <summary>A place that holds things and can be hauled from or to.</summary>
public sealed class Site
{
    public required SiteId Id { get; init; }

    /// <summary>Meters from the map origin.</summary>
    public required Vector2 Position { get; init; }

    public Stock Stock { get; } = new();
    public Dictionary<ResourceId, StockTarget> Targets { get; } = new();
    public Production? Production { get; set; }

    /// <summary>Our people are supplied from this stock.</summary>
    public bool IsHeadquarters { get; set; }

    /// <summary>Time spent on the current batch; null when none is in progress.</summary>
    public double? BatchElapsed { get; set; }
}
