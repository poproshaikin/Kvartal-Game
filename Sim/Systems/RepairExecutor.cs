using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

/// <summary>Several people on one substation finish it sooner.</summary>
public sealed class RepairExecutor(World world, INavigator navigator) : IWorkExecutor
{
    public bool Handles(Work work) => work is Repair;

    public bool Handles(Activity activity) => activity is Repairing;

    public float DistanceTo(Person person, Work work) =>
        Vector2.Distance(person.Position, world.Substations[((Repair)work).Substation].Position);

    public IdleReason? TryStart(Person person, Assignment assignment)
    {
        var substation = world.Substations[((Repair)assignment.Work).Substation];
        if (substation.Working)
        {
            // Somebody else finished it.
            person.Assignments.Remove(assignment);
            return IdleReason.NoAssignments;
        }

        if (!navigator.TrySend(person, substation.Position))
        {
            return IdleReason.NoPath;
        }

        person.Current = new Repairing(assignment.Id, substation.Id);
        return null;
    }

    public void Step(Person person, float dt)
    {
        // Still walking.
        if (person.Path.Count > 0)
        {
            return;
        }

        var repairing = (Repairing)person.Current!;
        var substation = world.Substations[repairing.Substation];
        substation.Repaired = Math.Min(substation.Repaired + dt, substation.RepairSeconds);
        if (substation.Working)
        {
            person.Assignments.RemoveAll(a => a.Id == repairing.Assignment);
            person.Current = null;
        }
    }

    public void Cancel(Person person, Assignment removed)
    {
        // What is already done stays done.
        if (person.Current is Repairing repairing && repairing.Assignment == removed.Id)
        {
            person.Current = null;
            person.Path.Clear();
        }
    }
}
