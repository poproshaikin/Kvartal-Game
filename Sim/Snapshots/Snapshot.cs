using Kvartal.Sim.Model;

namespace Kvartal.Sim.Snapshots;

/// <summary>What a player sees of the world at one moment.</summary>
public sealed record Snapshot(
    long Tick,
    IReadOnlyList<PersonSnapshot> People,
    IReadOnlyList<SiteSnapshot> Sites,
    IReadOnlyList<RouteSnapshot> Routes,
    IReadOnlyList<WorkerSnapshot> Workers,
    IReadOnlyList<CommunitySnapshot> Communities,
    IReadOnlyList<SubstationSnapshot> Substations,
    IReadOnlyList<VehicleSnapshot> Vehicles);

public sealed record VehicleSnapshot(int Id, string Kind, float X, float Y, int? Holder);

/// <summary>Only substations somebody has worked on; the rest are as the map has them, broken.</summary>
/// <param name="Progress">1 when it works.</param>
/// <param name="Quarters">The lit quarters, empty until it works.</param>
public sealed record SubstationSnapshot(int Id, double Progress, IReadOnlyList<int> Quarters);

/// <summary>How a community regards the viewing player, and what for.</summary>
public sealed record CommunitySnapshot(
    int Quarter,
    int SupplyPoint,
    double Influence,
    IReadOnlyDictionary<string, double> Deeds);

public readonly record struct RouteSnapshot(int Id, int From, int To);

public readonly record struct PersonSnapshot(int Id, float X, float Y);

public sealed record SiteSnapshot(
    int Id,
    float X,
    float Y,
    bool Headquarters,
    IReadOnlyList<string> Produces,
    IReadOnlyDictionary<string, double> Stock,
    IReadOnlyDictionary<string, double> Capacity,
    IReadOnlyDictionary<string, double> DaysLeft,
    // Set for the supply point of a community.
    int? Residents);

/// <summary>Extra facts about one of the player's own people.</summary>
public sealed record WorkerSnapshot(
    int Id, double Cargo, IdleReason? Idle, bool Repairing, IReadOnlyList<AssignmentSnapshot> Assignments);

/// <summary>A standing haul has a route; a one-off delivery has a destination and an amount.</summary>
public sealed record AssignmentSnapshot(
    int Id,
    int Priority,
    string Resource,
    int? Route = null,
    int? From = null,
    int? To = null,
    double? Amount = null,
    int? Substation = null,
    int? Vehicle = null);
