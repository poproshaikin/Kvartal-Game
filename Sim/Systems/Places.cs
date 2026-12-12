using System.Numerics;
using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

public interface IPlaces
{
    Vector2 Position(Place place);

    Stock Stock(Place place);

    /// <summary>The site, if the place is one.</summary>
    Site? SiteOf(Place place);
}

public sealed class Places(World world) : IPlaces
{
    public Vector2 Position(Place place) => place switch
    {
        AtSite site => world.Sites[site.Site].Position,
        AtVehicle vehicle => world.Vehicles[vehicle.Vehicle].Position,
        _ => throw new NotSupportedException(place.GetType().Name),
    };

    public Stock Stock(Place place) => place switch
    {
        AtSite site => world.Sites[site.Site].Stock,
        AtVehicle vehicle => world.Vehicles[vehicle.Vehicle].Stock,
        _ => throw new NotSupportedException(place.GetType().Name),
    };

    public Site? SiteOf(Place place) => place is AtSite site ? world.Sites[site.Site] : null;
}
