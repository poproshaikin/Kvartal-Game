namespace Kvartal.Sim.Model;

/// <summary>What a person is doing right now.</summary>
public abstract record Activity;

public sealed record Hauling(Haul Haul, HaulStage Stage) : Activity;

public enum HaulStage
{
    ToSource,
    ToDestination,
}
