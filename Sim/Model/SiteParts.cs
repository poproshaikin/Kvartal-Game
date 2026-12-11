namespace Kvartal.Sim.Model;

public sealed class RepairJob
{
    /// <summary>What has to be brought to the site before work can start.</summary>
    public required IReadOnlyList<ResourceAmount> Needs { get; init; }

    /// <summary>Seconds of one person's work it takes.</summary>
    public required double Seconds { get; init; }

    public double Done { get; set; }

    public bool Finished => Done >= Seconds;
}

/// <summary>A place people stand guard at.</summary>
public sealed class GuardDuty
{
    /// <summary>A guard may step away for other work only if this many stay.</summary>
    public int Keep { get; set; }
}

/// <param name="Quarters">The quarters that get light from here.</param>
public sealed record PowerSupply(IReadOnlyList<int> Quarters);
