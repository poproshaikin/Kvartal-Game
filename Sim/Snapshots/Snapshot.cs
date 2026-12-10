namespace Kvartal.Sim.Snapshots;

/// <summary>What a player sees of the world at one moment.</summary>
public sealed record Snapshot(long Tick, IReadOnlyList<PersonSnapshot> People);

public readonly record struct PersonSnapshot(int Id, float X, float Y);
