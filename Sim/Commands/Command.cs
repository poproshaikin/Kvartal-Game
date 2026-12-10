namespace Kvartal.Sim.Commands;

public readonly record struct PlayerId(int Value);

/// <summary>A request from a player. The interface never changes the world itself.</summary>
public abstract record Command(PlayerId Player);

/// <param name="Speed">Simulation steps per real tick; 0 is pause.</param>
public sealed record SetSpeed(PlayerId Player, int Speed) : Command(Player);
