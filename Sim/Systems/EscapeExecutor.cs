using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

/// <summary>The victim's side of a robbery. Nobody orders it, so it handles no work.</summary>
public sealed class EscapeExecutor(World world) : IWorkExecutor
{
    public bool Handles(Work work) => false;

    public bool Handles(Activity activity) => activity is Threatened or Fleeing;

    public float DistanceTo(Person person, Work work) => float.MaxValue;

    public IdleReason? TryStart(Person person, Assignment assignment) => IdleReason.NoAssignments;

    public void Cancel(Person person, Assignment removed)
    {
    }

    public void Step(Person person, float dt)
    {
        var (robber, arrived) = person.Current switch
        {
            Threatened threatened => (threatened.By, false),
            Fleeing fleeing => (fleeing.From, person.Path.Count == 0),
            _ => throw new InvalidOperationException("Not in danger."),
        };

        var over = !world.People.TryGetValue(robber, out var other)
                   || other.Current is not Robbing robbing || robbing.Victim != person.Id;
        if (over || arrived)
        {
            person.Path.Clear();
            person.Pace = 1;
            person.Current = null;
        }
    }
}
