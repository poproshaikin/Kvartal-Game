using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.Quarters;
using Kvartal.Sim.Streets;

namespace Kvartal.Sandbox;

/// <summary>A hand-made scene until the player can set these things up.</summary>
public sealed class WaterDemo(World world, StreetGraph graph) : IWaterDemo
{
    public static readonly ResourceId Water = new("water");

    public static readonly ResourceId Materials = new("materials");

    public void Build(Vector2 pump, Vector2 headquarters, int haulers, IReadOnlyList<Quarter> quarters)
    {
        // A liter of water takes a liter and weighs a kilogram.
        world.Resources[Water] = new ResourceKind(Water, 1, 1);
        // Counted in kilograms; bulky, a kilogram takes two liters.
        world.Resources[Materials] = new ResourceKind(Materials, 2, 1);

        var source = new Site
        {
            Id = new SiteId(1),
            Kind = "pump",
            Position = OnStreet(pump),
            Production = new Production([], [new ResourceAmount(Water, 20)], 20),
        };
        var home = new Site
        {
            Id = new SiteId(2), Kind = Site.HeadquartersKind, Position = OnStreet(headquarters), Owner = new PlayerId(1),
        };
        home.Targets[Water] = new StockTarget { Low = 60, Enough = 100 };
        source.Stock.Capacity[Water] = 100;
        home.Stock.Capacity[Water] = 200;
        world.Sites.Add(source.Id, source);
        world.Sites.Add(home.Id, home);

        var route = new Route { Id = new RouteId(1), From = source.Id, To = home.Id };
        world.Routes.Add(route.Id, route);
        AddNeighbours(source, home, quarters);

        // A garage with materials lying ready.
        var garage = new Site { Id = new SiteId(4), Kind = "garage", Position = OnStreet(home.Position + new Vector2(-70, 80)) };
        garage.Stock.Add(new ResourceAmount(Materials, 200));
        world.Sites.Add(garage.Id, garage);

        // One cart by the headquarters, a few steps aside so both can be seen.
        var cart = new Vehicle
        {
            Id = new VehicleId(1), Kind = "cart", Limit = new CarryLimit(200, 120), Owner = new PlayerId(1),
            Position = OnStreet(home.Position + new Vector2(25, 15)),
        };
        world.Vehicles.Add(cart.Id, cart);

        for (var i = 0; i < haulers; i++)
        {
            var person = new Person { Id = new PersonId(i), Position = home.Position, Owner = new PlayerId(1) };
            person.Assignments.Add(new Assignment(new AssignmentId(++world.LastAssignmentId), new Haul(route.Id, Water), 1));
            world.People.Add(person.Id, person);
        }

        AddGang(haulers);
    }

    /// <summary>Three robbers by the neighbours' supply point, on the way of whoever carries there.</summary>
    private void AddGang(int firstPersonId)
    {
        var neighbours = world.Sites[new SiteId(3)].Position;
        var lair = new Site
        {
            Id = new SiteId(5), Kind = "lair", Owner = new PlayerId(2),
            Position = OnStreet(neighbours + new Vector2(20, -12)),
        };
        world.Sites.Add(lair.Id, lair);

        for (var i = 0; i < 3; i++)
        {
            var robber = new Person { Id = new PersonId(firstPersonId + i), Position = lair.Position, Owner = lair.Owner };
            robber.OnThreat = Reaction.Fight;
            world.People.Add(robber.Id, robber);
        }
    }

    /// <summary>One community next door. Nobody carries to it until ordered to.</summary>
    private void AddNeighbours(Site source, Site home, IReadOnlyList<Quarter> quarters)
    {
        // Far enough that it is not the yard of the headquarters itself.
        var quarter = quarters
            .Where(q => q.Residents >= 200 && Vector2.Distance(q.Position, home.Position) >= 150)
            .MinBy(q => Vector2.DistanceSquared(q.Position, home.Position))!;

        var point = new Site { Id = new SiteId(3), Kind = "supplyPoint", Position = OnStreet(quarter.Position) };
        point.Targets[Water] = new StockTarget { Low = 500, Enough = 1000 };
        point.Stock.Capacity[Water] = 1000;
        world.Sites.Add(point.Id, point);

        var route = new Route { Id = new RouteId(2), From = source.Id, To = point.Id };
        world.Routes.Add(route.Id, route);

        var community = new Community
        {
            Id = new CommunityId(1), QuarterId = quarter.Id, Residents = quarter.Residents, SupplyPoint = point.Id,
        };
        world.Communities.Add(community.Id, community);
    }

    private Vector2 OnStreet(Vector2 point) =>
        graph.Nodes.MinBy(n => Vector2.DistanceSquared(n.Position, point)).Position;
}
