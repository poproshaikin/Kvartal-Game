using System.Numerics;
using Kvartal.Sim.Model;

namespace Kvartal.Sim.Commands;

/// <summary>A request from a player. The interface never changes the world itself.</summary>
public abstract record Command(PlayerId Player);

/// <param name="Speed">Simulation steps per real tick; 0 is pause.</param>
public sealed record SetSpeed(PlayerId Player, int Speed) : Command(Player);

public sealed record Assign(PlayerId Player, PersonId Person, Work Work, int Priority) : Command(Player);

public sealed record Unassign(PlayerId Player, PersonId Person, AssignmentId Assignment) : Command(Player);

public sealed record SetReaction(PlayerId Player, PersonId Person, Reaction OnThreat) : Command(Player);

// Direct orders. They cut short whatever the people are doing and hold until released.
public sealed record MoveTo(PlayerId Player, IReadOnlyList<PersonId> People, Vector2 Point) : Command(Player);

public sealed record Attack(PlayerId Player, IReadOnlyList<PersonId> People, PersonId Target) : Command(Player);

public sealed record RunAway(PlayerId Player, IReadOnlyList<PersonId> People) : Command(Player);

public sealed record Release(PlayerId Player, IReadOnlyList<PersonId> People) : Command(Player);

public sealed record PlacePost(PlayerId Player, Vector2 Point) : Command(Player);

public sealed record RemovePost(PlayerId Player, SiteId Post) : Command(Player);

public sealed record SetKeep(PlayerId Player, SiteId Post, int Keep) : Command(Player);

/// <summary>Leave the cart where you are, after delivering what is on it.</summary>
public sealed record LeaveVehicle(PlayerId Player, PersonId Person) : Command(Player);
