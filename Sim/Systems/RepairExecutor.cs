using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

/// <summary>Several people on one site finish it sooner.</summary>
public sealed class RepairExecutor(World world, INavigator navigator) : IWorkExecutor
{
    public bool Handles(Work work) => work is Repair;

    public bool Handles(Activity activity) => activity is Repairing;

    public float DistanceTo(Person person, Work work) =>
        Vector2.Distance(person.Position, world.Sites[((Repair)work).Site].Position);

    public IdleReason? TryStart(Person person, Assignment assignment)
    {
        var site = world.Sites[((Repair)assignment.Work).Site];
        if (!site.Broken)
        {
            // Somebody else finished it.
            person.Assignments.Remove(assignment);
            return IdleReason.NoAssignments;
        }

        if (!navigator.TrySend(person, site.Position))
        {
            return IdleReason.NoPath;
        }

        person.Current = new Repairing(assignment.Id, site.Id);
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
        var job = world.Sites[repairing.Site].Repair!;
        job.Done = Math.Min(job.Done + dt, job.Seconds);
        if (job.Finished)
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
