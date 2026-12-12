using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

/// <summary>The one place that decides whether an activity may be torn away by another.</summary>
public interface IInterruptions
{
    bool Allows(Person person, Activity next);

    /// <summary>
    /// Drops whatever the person was doing (path, pace, idle state) and starts <paramref name="next"/>,
    /// if it is more urgent than the current activity. Returns false and changes nothing otherwise.
    /// </summary>
    bool TryInterrupt(Person person, Activity next);

    /// <summary>
    /// The same, without the urgency check, for the few cases that are exceptions by design: the player's orders,
    /// and someone standing under orders who goes for a robber on their own and then returns to standing.
    /// </summary>
    void Start(Person person, Activity next);
}

public sealed class Interruptions : IInterruptions
{
    public bool Allows(Person person, Activity next) =>
        person.Current is null || next.Urgency > person.Current.Urgency;

    public bool TryInterrupt(Person person, Activity next)
    {
        if (!Allows(person, next))
        {
            return false;
        }

        Start(person, next);
        return true;
    }

    public void Start(Person person, Activity next)
    {
        person.Path.Clear();
        person.Pace = 1;
        person.Idle = null;
        person.Current = next;
    }
}
