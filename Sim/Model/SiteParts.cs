namespace Kvartal.Sim.Model;

public sealed class RepairJob
{
    /// <summary>Seconds of one person's work it takes.</summary>
    public required double Seconds { get; init; }

    public double Done { get; set; }

    public bool Finished => Done >= Seconds;
}

/// <param name="Quarters">The quarters that get light from here.</param>
public sealed record PowerSupply(IReadOnlyList<int> Quarters);
