using Kvartal.Sim.Model;
using Kvartal.Sim.Systems;

namespace Kvartal.Sim.Commands;

public sealed class AssignmentCommandHandler(World world, IReadOnlyList<IWorkExecutor> executors, IOrders orders)
    : ICommandHandler
{
    public void Handle(Command command)
    {
        switch (command)
        {
            case Assign assign:
                Add(assign);
                break;
            case Unassign unassign:
                Remove(unassign);
                break;
            case LeaveVehicle leave:
                Leave(leave);
                break;
            case SetReaction set when Own(set.Player, set.Person) is { } person:
                person.OnThreat = set.OnThreat;
                break;
            case PlacePost place:
                var id = new SiteId(world.Sites.Keys.Max(s => s.Value) + 1);
                world.Sites.Add(id, new Site
                {
                    Id = id, Kind = "post", Owner = place.Player, Position = place.Point, Guards = new GuardDuty(),
                });
                break;
            case RemovePost remove when Post(remove.Player, remove.Post) is { } post:
                Remove(post);
                break;
            case SetKeep keep when keep.Keep >= 0 && Post(keep.Player, keep.Post) is { Guards: { } duty }:
                duty.Keep = keep.Keep;
                break;
            case MoveTo move:
                orders.MoveTo(Own(move.Player, move.People), move.Point);
                break;
            case Attack attack when world.People.TryGetValue(attack.Target, out var target)
                                    && target.Owner is { } owner && owner != attack.Player:
                orders.Attack(Own(attack.Player, attack.People), target);
                break;
            case RunAway run:
                orders.RunAway(Own(run.Player, run.People));
                break;
            case Release release:
                orders.Release(Own(release.Player, release.People));
                break;
        }
    }

    private void Add(Assign command)
    {
        if (Own(command.Player, command.Person) is not { } person
            || command.Priority < 1
            || !Possible(command.Player, command.Work)
            // One assignment to a post is enough.
            || (command.Work is Guard && person.Assignments.Any(a => a.Work == command.Work)))
        {
            return;
        }

        var id = new AssignmentId(++world.LastAssignmentId);
        person.Assignments.Add(new Assignment(id, command.Work, command.Priority));

        // New work ends an earlier "stand here".
        if (person.Current is Moving)
        {
            orders.Release([person]);
        }
    }

    private void Remove(Unassign command)
    {
        if (Own(command.Player, command.Person) is not { } person
            || person.Assignments.Find(a => a.Id == command.Assignment) is not { } assignment)
        {
            return;
        }

        person.Assignments.Remove(assignment);

        if (person.Current is { } activity)
        {
            executors.First(e => e.Handles(activity)).Cancel(person, assignment);
        }
    }

    private Site? Post(PlayerId player, SiteId id) =>
        world.Sites.TryGetValue(id, out var site) && site.Guards is not null && site.Owner == player ? site : null;

    // The post goes, and with it the assignments to it.
    private void Remove(Site post)
    {
        var work = new Guard(post.Id);
        foreach (var person in world.People.Values)
        {
            foreach (var assignment in person.Assignments.Where(a => a.Work == work).ToList())
            {
                person.Assignments.Remove(assignment);
                if (person.Current is { } activity)
                {
                    executors.First(e => e.Handles(activity)).Cancel(person, assignment);
                }
            }
        }

        world.Sites.Remove(post.Id);
    }

    private void Leave(LeaveVehicle command)
    {
        if (Own(command.Player, command.Person) is not { } person)
        {
            return;
        }

        if (person.Driving is { } vehicle)
        {
            vehicle.Leaving = true;
        }
    }

    private bool Possible(PlayerId player, Work work) => work switch
    {
        // Only strangers who belong to somebody: passers-by are left alone.
        Rob rob => world.People.TryGetValue(rob.Victim, out var victim) && victim.Owner is { } owner && owner != player,
        TakeVehicle take => world.Vehicles.TryGetValue(take.Vehicle, out var vehicle) && world.DriverOf(vehicle) is null,
        Haul haul => world.Routes.ContainsKey(haul.Route),
        Deliver order => order.Amount > 0
            && order.From != order.To
            && world.Sites.ContainsKey(order.To)
            && (order.From is not { } from || world.Sites.ContainsKey(from)),
        Drive drive => Usable(player, drive.Vehicle) && world.Sites.ContainsKey(drive.To),
        Carry order => order.Amount > 0
            && order.From != order.To
            && world.Resources.ContainsKey(order.Resource)
            && Exists(player, order.From)
            && Exists(player, order.To),
        Repair repair => world.Sites.TryGetValue(repair.Site, out var site) && site.Broken,
        Guard guard => Post(player, guard.Post) is not null,
        _ => false,
    };

    private bool Exists(PlayerId player, Place place) => place switch
    {
        AtSite site => world.Sites.ContainsKey(site.Site),
        AtVehicle vehicle => Usable(player, vehicle.Vehicle),
        _ => false,
    };

    // Somebody else's vehicle is not the player's to drive or to rummage in.
    private bool Usable(PlayerId player, VehicleId id) =>
        world.Vehicles.TryGetValue(id, out var vehicle) && (vehicle.Owner is null || vehicle.Owner == player);

    private List<Person> Own(PlayerId player, IReadOnlyList<PersonId> ids) =>
        ids.Select(id => Own(player, id)).OfType<Person>().ToList();

    private Person? Own(PlayerId player, PersonId id) =>
        world.People.TryGetValue(id, out var person) && person.Owner == player ? person : null;
}
