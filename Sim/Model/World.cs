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

    /// <summary>The highest site id ever given out, so that a removed site's id does not come back.</summary>
    public int LastSiteId { get; set; }

    public SiteId NewSiteId()
    {
        // Sites placed at start bring their own ids.
        LastSiteId = Math.Max(LastSiteId, Sites.Count == 0 ? 0 : Sites.Keys.Max(s => s.Value)) + 1;
        return new SiteId(LastSiteId);
    }

    public Person? DriverOf(Vehicle vehicle) => People.Values.FirstOrDefault(p => p.Driving == vehicle);
}
