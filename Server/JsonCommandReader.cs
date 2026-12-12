using System.Numerics;
using System.Text.Json;
using Kvartal.Sim.Commands;
using Kvartal.Sim.Model;

namespace Kvartal.Server;

public sealed class JsonCommandReader : ICommandReader
{
    private sealed record Message(
        string? Type, int? Speed, int? Person, int? Route, string? Resource, int? Priority, int? Assignment,
        int? From, int? To, double? Amount, int? Site, int? Vehicle, string? Reaction,
        int[]? People, float? X, float? Y, int? Target, int? Keep, int? FromVehicle, int? ToVehicle);

    public Command? Read(ReadOnlySpan<byte> message, PlayerId player)
    {
        try
        {
            return JsonSerializer.Deserialize<Message>(message, JsonSerializerOptions.Web) switch
            {
                { Type: "setSpeed", Speed: { } speed } => new SetSpeed(player, speed),
                { Type: "assign", Person: { } person, Route: { } route, Resource: { } resource, Priority: { } priority } =>
                    new Assign(player, new PersonId(person), new Haul(new RouteId(route), new ResourceId(resource)), priority),
                { Type: "deliver", Person: { } person, To: { } to, Resource: { } resource, Amount: { } amount, Priority: { } priority } dto =>
                    new Assign(
                        player,
                        new PersonId(person),
                        new Deliver(
                            dto.From is { } from ? new SiteId(from) : null,
                            new SiteId(to),
                            new ResourceId(resource),
                            amount),
                        priority),
                { Type: "drive", Person: { } person, Vehicle: { } vehicle, Site: { } site, Priority: { } priority } =>
                    new Assign(player, new PersonId(person), new Drive(new VehicleId(vehicle), new SiteId(site)), priority),
                { Type: "carry", Person: { } person, Resource: { } resource, Amount: { } amount, Priority: { } priority } dto
                    when At(dto.From, dto.FromVehicle) is { } from && At(dto.To, dto.ToVehicle) is { } to =>
                    new Assign(player, new PersonId(person), new Carry(from, to, new ResourceId(resource), amount), priority),
                { Type: "repair",Person: { } person, Site: { } site, Priority: { } priority } =>
                    new Assign(player, new PersonId(person), new Repair(new SiteId(site)), priority),
                { Type: "take", Person: { } person, Vehicle: { } vehicle, Priority: { } priority } =>
                    new Assign(player, new PersonId(person), new TakeVehicle(new VehicleId(vehicle)), priority),
                { Type: "leave", Person: { } person } => new LeaveVehicle(player, new PersonId(person)),
                { Type: "reaction", Person: { } person, Reaction: { } name } when Enum.TryParse<Reaction>(name, out var reaction) =>
                    new SetReaction(player, new PersonId(person), reaction),
                { Type: "move", People: { } people, X: { } x, Y: { } y } => new MoveTo(player, Ids(people), new Vector2(x, y)),
                { Type: "attack", People: { } people, Target: { } target } =>
                    new Attack(player, Ids(people), new PersonId(target)),
                { Type: "run", People: { } people } => new RunAway(player, Ids(people)),
                { Type: "release", People: { } people } => new Release(player, Ids(people)),
                { Type: "placePost", X: { } x, Y: { } y } => new PlacePost(player, new Vector2(x, y)),
                { Type: "removePost", Site: { } site } => new RemovePost(player, new SiteId(site)),
                { Type: "keep", Site: { } site, Keep: { } keep } => new SetKeep(player, new SiteId(site), keep),
                { Type: "guard", Person: { } person, Site: { } site, Priority: { } priority } =>
                    new Assign(player, new PersonId(person), new Guard(new SiteId(site)), priority),
                { Type: "unassign", Person: { } person, Assignment: { } assignment } =>
                    new Unassign(player, new PersonId(person), new AssignmentId(assignment)),
                _ => null,
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Exactly one of the two names the place.
    private static Place? At(int? site, int? vehicle) => (site, vehicle) switch
    {
        ({ } id, null) => new AtSite(new SiteId(id)),
        (null, { } id) => new AtVehicle(new VehicleId(id)),
        _ => null,
    };

    private static PersonId[] Ids(int[] people) => people.Select(id => new PersonId(id)).ToArray();
}
