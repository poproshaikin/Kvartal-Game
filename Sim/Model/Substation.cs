using System.Numerics;

namespace Kvartal.Sim.Model;

public readonly record struct SubstationId(int Value);

/// <summary>Gives light to its quarters once repaired.</summary>
public sealed class Substation
{
    public required SubstationId Id { get; init; }
    public required Vector2 Position { get; init; }

    /// <summary>The quarters it supplies.</summary>
    public required IReadOnlyList<int> Quarters { get; init; }

    /// <summary>Seconds of one person's work it takes.</summary>
    public required double RepairSeconds { get; init; }

    public double Repaired { get; set; }

    public bool Working => Repaired >= RepairSeconds;
}
