namespace Kvartal.Sim.Model;

/// <summary>The whole game state. Data only.</summary>
public sealed class World
{
    public Dictionary<PersonId, Person> People { get; } = new();
    public Dictionary<SiteId, Site> Sites { get; } = new();
    public Dictionary<RouteId, Route> Routes { get; } = new();
}
