using Kvartal.Sim.Model;

namespace Kvartal.Sim.Snapshots;

/// <summary>What a player sees of the world at one moment.</summary>
public sealed record Snapshot(
    long Tick,
    IReadOnlyList<PersonSnapshot> People,
    IReadOnlyList<SiteSnapshot> Sites,
    IReadOnlyList<WorkerSnapshot> Workers);

public readonly record struct PersonSnapshot(int Id, float X, float Y);

public sealed record SiteSnapshot(
    int Id,
    float X,
    float Y,
    bool Headquarters,
    IReadOnlyList<string> Produces,
    IReadOnlyDictionary<string, double> Stock);

/// <summary>Extra facts about one of the player's own people.</summary>
public sealed record WorkerSnapshot(int Id, double Cargo, IdleReason? Idle, IReadOnlyList<AssignmentSnapshot> Assignments);

public sealed record AssignmentSnapshot(int Id, int Route, string Resource, int Priority);
