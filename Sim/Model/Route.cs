namespace Kvartal.Sim.Model;

/// <summary>A way from one site to another. What is carried along it is up to the assignment.</summary>
public sealed class Route
{
    public required RouteId Id { get; init; }
    public required SiteId From { get; init; }
    public required SiteId To { get; init; }
}
