using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

public sealed class TakeVehicleExecutor(World world, INavigator navigator) : IWorkExecutor
{
    public bool Handles(Work work) => work is TakeVehicle;

    public bool Handles(Activity activity) => activity is Fetching;

    // The vehicle serves the other work, so it comes before anything of the same priority.
    public float DistanceTo(Person person, Work work) => 0;

    public IdleReason? TryStart(Person person, Assignment assignment)
    {
        var vehicle = world.Vehicles[((TakeVehicle)assignment.Work).Vehicle];
        if (world.DriverOf(vehicle) is not null || person.Driving is not null
            || person.Hands.Amounts.Values.Sum() > 1e-6)
        {
            // Somebody has it, or this one already drives or carries something: the order is moot.
            person.Assignments.Remove(assignment);
            return IdleReason.NoAssignments;
        }

        if (!navigator.TrySend(person, vehicle.Position))
        {
            return IdleReason.NoPath;
        }

        person.Current = new Fetching(assignment.Id, vehicle.Id);
        return null;
    }

    public void Step(Person person, float dt)
    {
        // Still walking.
        if (person.Path.Count > 0)
        {
            return;
        }

        var fetching = (Fetching)person.Current!;
        var vehicle = world.Vehicles[fetching.Vehicle];
        if (world.DriverOf(vehicle) is null && person.Driving is null)
        {
            person.Driving = vehicle;
            vehicle.Leaving = false;
        }

        person.Assignments.RemoveAll(a => a.Id == fetching.Assignment);
        person.Current = null;
    }

    public void Cancel(Person person, Assignment removed)
    {
        if (person.Current is Fetching fetching && fetching.Assignment == removed.Id)
        {
            person.Current = null;
            person.Path.Clear();
        }
    }
}
