using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

/// <summary>Busy people carry on; free ones pick from their assignments.</summary>
public sealed class WorkSystem(World world, IReadOnlyList<IWorkExecutor> executors) : IWorkSystem
{
    public void Step(float dt)
    {
        foreach (var person in world.People.Values)
        {
            if (person.Current is { } activity)
            {
                executors.First(e => e.Handles(activity)).Step(person, dt);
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
            .Select(a => (Assignment: a, Executor: executors.First(e => e.Handles(a.Work))))
            // Direct orders come before standing work. A trip already under way is finished first.
            .OrderByDescending(x => x.Assignment.Work.OneOff)
            .ThenBy(x => x.Assignment.Priority)
            .ThenBy(x => x.Executor.DistanceTo(person, x.Assignment.Work))
            .ToList();

        IdleReason? reason = null;
        foreach (var (assignment, executor) in ordered)
        {
            var failed = executor.TryStart(person, assignment);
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
