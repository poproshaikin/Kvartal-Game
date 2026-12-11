using System.Numerics;

namespace Kvartal.Sim.Model;

/// <summary>A place that holds things and can be hauled from or to. What it does is up to its optional parts.</summary>
public sealed class Site
{
    public const string HeadquartersKind = "headquarters";

    public required SiteId Id { get; init; }

    /// <summary>What sort of place it is: "pump", "substation" and so on.</summary>
    public required string Kind { get; init; }

    /// <summary>Meters from the map origin.</summary>
    public required Vector2 Position { get; init; }

    public Stock Stock { get; } = new();
    public Dictionary<ResourceId, StockTarget> Targets { get; } = new();
    public Production? Production { get; set; }

    /// <summary>Broken until this is done; null if it never was.</summary>
    public RepairJob? Repair { get; set; }

    public GuardDuty? Guards { get; set; }

    /// <summary>Gives light once nothing is left to repair.</summary>
    public PowerSupply? Power { get; set; }

    /// <summary>Whose site this is; null if nobody's.</summary>
    public PlayerId? Owner { get; set; }

    /// <summary>The owner's people are supplied from this stock.</summary>
    public bool IsHeadquarters => Kind == HeadquartersKind;

    public bool Broken => Repair is { Finished: false };

    /// <summary>Time spent on the current batch; null when none is in progress.</summary>
    public double? BatchElapsed { get; set; }
}
