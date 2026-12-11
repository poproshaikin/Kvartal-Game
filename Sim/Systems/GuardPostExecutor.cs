using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;

namespace Kvartal.Sim.Systems;

/// <summary>
/// Being at a post. Now and then the guard steps away so that more important work gets a chance, if enough
/// others stay; the assignment brings them back.
/// </summary>
public sealed class GuardPostExecutor(World world, INavigator navigator) : IWorkExecutor
{
    private const double LookSeconds = 30;
    private const float Arrived = 5;

    public bool Handles(Work work) => work is Guard;

    public bool Handles(Activity activity) => activity is Guarding;

    public float DistanceTo(Person person, Work work) =>
        world.Sites.TryGetValue(((Guard)work).Post, out var site)
            ? Vector2.Distance(person.Position, site.Position)
            : float.MaxValue;

    public IdleReason? TryStart(Person person, Assignment assignment)
    {
        var guard = (Guard)assignment.Work;
        if (!world.Sites.TryGetValue(guard.Post, out var site))
        {
            person.Assignments.Remove(assignment);
            return IdleReason.NoAssignments;
        }

        if (Vector2.Distance(person.Position, site.Position) > Arrived && !navigator.TrySend(person, site.Position))
        {
            return IdleReason.NoPath;
        }

        person.Current = new Guarding(assignment.Id, guard.Post, LookSeconds);
        return null;
    }

    public void Step(Person person, float dt)
    {
        var guarding = (Guarding)person.Current!;
        // Badly hurt: goes to lie down. A direct one-off order: goes to do it.
        if (person.Wounded || person.Assignments.Any(a => a.Work.OneOff))
        {
            Leave(person);
            return;
        }

        var left = guarding.LookIn - dt;
        if (left > 0)
        {
            person.Current = guarding with { LookIn = left };
            return;
        }

        person.Current = guarding with { LookIn = LookSeconds };
        if (MayStepAway(person, guarding))
        {
            // The work system goes through the assignments again; with nothing better the guard stays.
            Leave(person);
        }
    }

    public void Cancel(Person person, Assignment removed)
    {
        if (person.Current is Guarding guarding && guarding.Assignment == removed.Id)
        {
            Leave(person);
        }
    }

    private bool MayStepAway(Person person, Guarding guarding)
    {
        var mine = person.Assignments.Find(a => a.Id == guarding.Assignment);
        if (mine is null || person.Assignments.All(a => a.Priority >= mine.Priority))
        {
            return false;
        }

        var others = world.People.Values.Count(p => p.Id != person.Id && p.Owner == person.Owner
            && p.Current is Guarding other && other.Post == guarding.Post && p.Path.Count == 0);
        return others >= (world.Sites[guarding.Post].Guards?.Keep ?? 0);
    }

    private static void Leave(Person person)
    {
        person.Path.Clear();
        person.Current = null;
    }
}
