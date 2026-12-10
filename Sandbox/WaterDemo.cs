using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.Streets;

namespace Kvartal.Sandbox;

/// <summary>A hand-made scene until the player can set these things up.</summary>
public sealed class WaterDemo(World world, StreetGraph graph) : IWaterDemo
{
    public static readonly ResourceId Water = new("water");

    public void Build(Vector2 pump, Vector2 headquarters, int haulers)
    {
        var source = new Site
        {
            Id = new SiteId(1),
            Position = OnStreet(pump),
            Production = new Production([], [new ResourceAmount(Water, 20)], 20),
        };
        var home = new Site { Id = new SiteId(2), Position = OnStreet(headquarters), IsHeadquarters = true, Owner = new PlayerId(1) };
        home.Targets[Water] = new StockTarget { Low = 60, Enough = 100 };
        source.Stock.Capacity[Water] = 100;
        home.Stock.Capacity[Water] = 200;
        world.Sites.Add(source.Id, source);
        world.Sites.Add(home.Id, home);

        var route = new Route { Id = new RouteId(1), From = source.Id, To = home.Id };
        world.Routes.Add(route.Id, route);

        for (var i = 0; i < haulers; i++)
        {
            var person = new Person { Id = new PersonId(i), Position = home.Position, Owner = new PlayerId(1) };
            person.Assignments.Add(new Assignment(new AssignmentId(++world.LastAssignmentId), new Haul(route.Id, Water), 1));
            world.People.Add(person.Id, person);
        }
    }

    private Vector2 OnStreet(Vector2 point) =>
        graph.Nodes.MinBy(n => Vector2.DistanceSquared(n.Position, point)).Position;
}
