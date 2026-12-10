namespace Kvartal.Sim.Model;

/// <summary>A kind of job a person can be assigned to.</summary>
public abstract record Work;

public sealed record Haul(RouteId Route, ResourceId Resource) : Work;

/// <param name="Priority">1 is the most important.</param>
public sealed record Assignment(AssignmentId Id, Work Work, int Priority);
