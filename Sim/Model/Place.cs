namespace Kvartal.Sim.Model;

/// <summary>Somewhere things can be taken from and put into: a site's stock or a vehicle's.</summary>
public abstract record Place;

public sealed record AtSite(SiteId Site) : Place;

public sealed record AtVehicle(VehicleId Vehicle) : Place;
