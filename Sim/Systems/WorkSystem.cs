using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

/// <summary>Busy people carry on; free ones pick from their assignments.</summary>
public sealed class WorkSystem(World world, IReadOnlyList<IWorkExecutor> executors) : IWorkSystem
{
    public void Step()
    {
        foreach (var person in world.People.Values)
        {
            if (person.Current is { } activity)
            {
                executors.First(e => e.Handles(activity)).Step(person);
            }
            else
            {
                Choose(person);
            }
        }
    }

    private void Choose(Person person)
    {
        if (person.Assignments.Count == 0)
        {
            person.Idle = IdleReason.NoAssignments;
            return;
        }

        var ordered = person.Assignments
            .Select(a => (a.Work, a.Priority, Executor: executors.First(e => e.Handles(a.Work))))
            .OrderBy(x => x.Priority)
            .ThenBy(x => x.Executor.DistanceTo(person, x.Work));

        IdleReason? reason = null;
        foreach (var (work, _, executor) in ordered)
        {
            var failed = executor.TryStart(person, work);
            if (failed is null)
            {
                person.Idle = null;
                return;
            }

            // Report what stops the most important work.
            reason ??= failed;
        }

        person.Idle = reason;
    }
}
