namespace Kvartal.Sim.Model;

/// <summary>What a person is doing right now.</summary>
public abstract record Activity;

public sealed record Hauling(Haul Haul, HaulStage Stage) : Activity;

/// <summary>The source is chosen when the trip starts.</summary>
public sealed record Delivering(AssignmentId Assignment, SiteId From, SiteId To, ResourceId Resource, HaulStage Stage)
    : Activity;

public sealed record Fetching(AssignmentId Assignment, VehicleId Vehicle) : Activity;

/// <param name="From">Where something is being fetched, on the way to it.</param>
/// <param name="Resource">What is being fetched there.</param>
public sealed record Repairing(
    AssignmentId Assignment, SiteId Site, SiteId? From, ResourceId? Resource, RepairStage Stage) : Activity;

public enum RepairStage
{
    ToSource,
    ToSite,

    /// <summary>Walking to the site, then working on it.</summary>
    Working,
}

public enum HaulStage
{
    ToSource,
    ToDestination,
}
