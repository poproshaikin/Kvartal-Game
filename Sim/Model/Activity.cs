using System.Numerics;

namespace Kvartal.Sim.Model;

/// <summary>What a person is doing right now.</summary>
public abstract record Activity;

public sealed record Hauling(Haul Haul, HaulStage Stage) : Activity;

/// <summary>The source is chosen when the trip starts.</summary>
public sealed record Delivering(AssignmentId Assignment, SiteId From, SiteId To, ResourceId Resource, HaulStage Stage)
    : Activity;

public sealed record Fetching(AssignmentId Assignment, VehicleId Vehicle) : Activity;

/// <param name="Threatening">How long the victim has been held, seconds.</param>
public sealed record Robbing(AssignmentId Assignment, PersonId Victim, double Threatening) : Activity;

/// <summary>Held by a robber.</summary>
public sealed record Threatened(PersonId By) : Activity;

/// <summary>Running home.</summary>
/// <param name="From">Stops as soon as this one gives up; null runs all the way.</param>
public sealed record Fleeing(PersonId? From) : Activity;

/// <summary>Ordered somewhere: walks there and stays until released.</summary>
public sealed record Moving : Activity;

/// <summary>Ordered to beat somebody. Neither fear nor habit interferes.</summary>
public sealed record Attacking(PersonId Target) : Activity;

/// <summary>Went on their own after a robber they noticed.</summary>
/// <param name="Post">Where to return.</param>
/// <param name="Holding">Was waiting under orders and goes back to that.</param>
public sealed record Intercepting(PersonId Target, Vector2 Post, bool Holding) : Activity;

/// <summary>On the way to a guard post, or standing there.</summary>
/// <param name="LookIn">Seconds until looking for more important work.</param>
public sealed record Guarding(AssignmentId Assignment, SiteId Post, double LookIn) : Activity;

/// <summary>Beating off whoever is robbing or attacking nearby.</summary>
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
