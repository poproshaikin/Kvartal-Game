namespace Kvartal.Sim.Model;

/// <summary>The whole game state. Data only.</summary>
public sealed class World
{
    public Dictionary<ResourceId, ResourceKind> Resources { get; } = new();
    public Dictionary<PersonId, Person> People { get; } = new();
    public Dictionary<VehicleId, Vehicle> Vehicles { get; } = new();
    public Dictionary<SiteId, Site> Sites { get; } = new();
    public Dictionary<RouteId, Route> Routes { get; } = new();
    public Dictionary<CommunityId, Community> Communities { get; } = new();
    /// <summary>Ids are never reused, so an old command cannot hit a new assignment.</summary>
    public int LastAssignmentId { get; set; }

    public Person? DriverOf(Vehicle vehicle) => People.Values.FirstOrDefault(p => p.Driving == vehicle);
}
