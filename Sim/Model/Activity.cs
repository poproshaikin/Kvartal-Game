namespace Kvartal.Sim.Model;

/// <summary>What a person is doing right now.</summary>
public abstract record Activity;

public sealed record Hauling(Haul Haul, HaulStage Stage) : Activity;

/// <summary>The source is chosen when the trip starts.</summary>
public sealed record Delivering(AssignmentId Assignment, SiteId From, SiteId To, ResourceId Resource, HaulStage Stage)
    : Activity;

public sealed record Fetching(AssignmentId Assignment, VehicleId Vehicle) : Activity;

/// <summary>Walking to the broken site, then working on it.</summary>
public sealed record Repairing(AssignmentId Assignment, SiteId Site) : Activity;

public enum HaulStage
{
    ToSource,
    ToDestination,
}
