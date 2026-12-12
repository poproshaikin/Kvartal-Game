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
    IReadOnlyList<VehicleSnapshot> Vehicles,
    // Ids of other players' people.
    IReadOnlyList<int> Hostiles);

public sealed record VehicleSnapshot(int Id, string Kind, float X, float Y, int? Holder);

/// <summary>How a community regards the viewing player, and what for.</summary>
public sealed record CommunitySnapshot(
    int Quarter,
    int SupplyPoint,
    double Influence,
    IReadOnlyDictionary<string, double> Deeds);

public readonly record struct RouteSnapshot(int Id, int From, int To);

public readonly record struct PersonSnapshot(int Id, float X, float Y);

/// <summary>Substations nobody has touched are left out: the client knows them from the map, broken.</summary>
public sealed record SiteSnapshot(
    int Id,
    string Kind,
    float X,
    float Y,
    bool Headquarters,
    IReadOnlyList<string> Produces,
    IReadOnlyDictionary<string, double> Stock,
    IReadOnlyDictionary<string, double> Capacity,
    IReadOnlyDictionary<string, double> DaysLeft,
    // Set for the supply point of a community.
    int? Residents,
    // How far the repair is, 0 to 1; null if the site never was broken.
    double? Repair,
    // What the repair needs; empty when nothing is left to repair.
    IReadOnlyDictionary<string, double> Needs,
    // The quarters it lights, empty until it works.
    IReadOnlyList<int> Lit,
    // Set for the viewer's guard posts: how many are there now and how many must stay.
    int? Guarding = null,
    int? Keep = null);

/// <summary>Extra facts about one of the player's own people.</summary>
public sealed record WorkerSnapshot(
    int Id,
    double Cargo,
    IdleReason? Idle,
    bool Repairing,
    Reaction OnThreat,
    // "threatened", "fleeing", "fighting", "recovering", "moving", "holding" or "attacking"; null when at ease.
    string? Danger,
    double Health,
    IReadOnlyList<AssignmentSnapshot> Assignments);

/// <summary>
/// A standing haul has a route; a one-off delivery has a destination and an amount. A drive has a vehicle and a
/// destination; carrying to or from a vehicle names it in place of the site.
/// </summary>
public sealed record AssignmentSnapshot(
    int Id,
    int Priority,
    string Resource,
    int? Route = null,
    int? From = null,
    int? To = null,
    double? Amount = null,
    int? Repair = null,
    int? Vehicle = null,
    int? Post = null,
    int? FromVehicle = null,
    int? ToVehicle = null);
