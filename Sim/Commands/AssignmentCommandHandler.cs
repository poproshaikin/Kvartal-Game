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
            || !Possible(command.Work))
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

        if (person.Current is { } activity)
        {
            executors.First(e => e.Handles(activity)).Cancel(person, assignment);
        }
    }

    private bool Possible(Work work) => work switch
    {
        Haul haul => world.Routes.ContainsKey(haul.Route),
        Deliver order => order.Amount > 0
            && order.From != order.To
            && world.Sites.ContainsKey(order.To)
            && (order.From is not { } from || world.Sites.ContainsKey(from)),
        Repair repair => world.Substations.TryGetValue(repair.Substation, out var substation) && !substation.Working,
        _ => false,
    };

    private Person? Own(PlayerId player, PersonId id) =>
        world.People.TryGetValue(id, out var person) && person.Owner == player ? person : null;
}
