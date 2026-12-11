namespace Kvartal.Sim.Model;

/// <summary>What a person is doing right now.</summary>
public abstract record Activity;

public sealed record Hauling(Haul Haul, HaulStage Stage) : Activity;

/// <summary>The source is chosen when the trip starts.</summary>
public sealed record Delivering(AssignmentId Assignment, SiteId From, SiteId To, ResourceId Resource, HaulStage Stage)
    : Activity;

public sealed record Fetching(AssignmentId Assignment, VehicleId Vehicle) : Activity;

/// <param name="Threatening">How long the victim has been held, seconds.</param>
/// <param name="RepathIn">Seconds until the route to the victim is looked up again.</param>
public sealed record Robbing(AssignmentId Assignment, PersonId Victim, double Threatening, double RepathIn) : Activity;

/// <summary>Held by a robber.</summary>
public sealed record Threatened(PersonId By) : Activity;

/// <summary>Running home.</summary>
/// <param name="From">Stops as soon as this one gives up; null runs all the way.</param>
public sealed record Fleeing(PersonId? From) : Activity;

/// <summary>Beating off whoever is robbing nearby.</summary>
public sealed record Fighting : Activity;

/// <summary>Badly hurt: goes home and stays until healed.</summary>
public sealed record Recovering : Activity;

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
