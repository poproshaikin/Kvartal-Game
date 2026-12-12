using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

/// <summary>Takes a vehicle to a site and leaves it there. What lies in it is not touched.</summary>
public sealed class DriveExecutor(World world, INavigator navigator) : IWorkExecutor
{
    // Vehicles do not go into buildings: they stop this short of the site, meters.
    private const float Parking = 8;

    public bool Handles(Work work) => work is Drive;

    public bool Handles(Activity activity) => activity is Relocating;

    public float DistanceTo(Person person, Work work)
    {
        var vehicle = world.Vehicles[((Drive)work).Vehicle];
        return person.Driving == vehicle ? 0 : Vector2.Distance(person.Position, vehicle.Position);
    }

    public IdleReason? TryStart(Person person, Assignment assignment)
    {
        var order = (Drive)assignment.Work;
        var vehicle = world.Vehicles[order.Vehicle];

        // The destination may be gone, or the hands full, which makes the order moot.
        if (!world.Sites.TryGetValue(order.To, out var site)
            || (person.Driving is null && person.Hands.Amounts.Values.Sum() > 1e-6))
        {
            person.Assignments.Remove(assignment);
            return IdleReason.NoAssignments;
        }

        Vector2 goal;
        if (person.Driving == vehicle)
        {
            goal = site.Position;
        }
        else if (person.Driving is null && world.DriverOf(vehicle) is null)
        {
            goal = vehicle.Position;
        }
        else
        {
            return IdleReason.VehicleBusy;
        }

        if (!navigator.TrySend(person, goal))
        {
            return IdleReason.NoPath;
        }

        person.Current = new Relocating(assignment.Id, vehicle.Id, site.Id);
        return null;
    }

    public void Step(Person person, float dt)
    {
        var relocating = (Relocating)person.Current!;
        var vehicle = world.Vehicles[relocating.Vehicle];
        if (!world.Sites.TryGetValue(relocating.To, out var site))
        {
            person.Current = null;
            person.Path.Clear();
            return;
        }

        if (person.Driving != vehicle)
        {
            Take(person, vehicle, site);
        }
        else if (person.Path.Count == 0 || Vector2.Distance(person.Position, site.Position) <= Parking)
        {
            Park(person, vehicle, relocating.Assignment);
        }
    }

    public void Cancel(Person person, Assignment removed)
    {
        // Whoever already drives the vehicle keeps it.
        if (person.Current is Relocating relocating && relocating.Assignment == removed.Id)
        {
            person.Current = null;
            person.Path.Clear();
        }
    }

    private void Take(Person person, Vehicle vehicle, Site site)
    {
        // Still walking.
        if (person.Path.Count > 0)
        {
            return;
        }

        if (person.Driving is not null || world.DriverOf(vehicle) is not null
            || Vector2.Distance(person.Position, vehicle.Position) > 1)
        {
            person.Current = null;
            return;
        }

        person.Driving = vehicle;
        vehicle.Leaving = false;
        if (!navigator.TrySend(person, site.Position))
        {
            person.Current = null;
        }
    }

    private static void Park(Person person, Vehicle vehicle, AssignmentId assignment)
    {
        vehicle.Position = person.Position;
        vehicle.Leaving = false;
        person.Driving = null;
        person.Path.Clear();
        person.Assignments.RemoveAll(a => a.Id == assignment);
        person.Current = null;
    }
}
