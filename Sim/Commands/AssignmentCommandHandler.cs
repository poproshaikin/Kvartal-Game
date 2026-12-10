using Kvartal.Sim.Model;
using Kvartal.Sim.Systems;

namespace Kvartal.Sim.Commands;

public sealed class AssignmentCommandHandler(World world, IReadOnlyList<IWorkExecutor> executors) : ICommandHandler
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
        }
    }

    private void Add(Assign command)
    {
        if (Own(command.Player, command.Person) is not { } person
            || command.Priority < 1
            || command.Work is Haul haul && !world.Routes.ContainsKey(haul.Route))
        {
            return;
        }

        var id = new AssignmentId(++world.LastAssignmentId);
        person.Assignments.Add(new Assignment(id, command.Work, command.Priority));
    }

    private void Remove(Unassign command)
    {
        if (Own(command.Player, command.Person) is not { } person
            || person.Assignments.Find(a => a.Id == command.Assignment) is not { } assignment)
        {
            return;
        }

        person.Assignments.Remove(assignment);

        // The same work may still be assigned another time.
        if (person.Current is { } activity && person.Assignments.All(a => a.Work != assignment.Work))
        {
            executors.First(e => e.Handles(activity)).Cancel(person, assignment.Work);
        }
    }

    private Person? Own(PlayerId player, PersonId id) =>
        world.People.TryGetValue(id, out var person) && person.Owner == player ? person : null;
}
