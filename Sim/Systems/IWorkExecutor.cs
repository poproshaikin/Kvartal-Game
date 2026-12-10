using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

/// <summary>The rules of one kind of work.</summary>
public interface IWorkExecutor
{
    bool Handles(Work work);
    bool Handles(Activity activity);

    /// <summary>How far the person is from where this work begins, meters.</summary>
    float DistanceTo(Person person, Work work);

    /// <summary>Takes up the work if it is needed.</summary>
    /// <returns>Null if started, otherwise why not.</returns>
    IdleReason? TryStart(Person person, Assignment assignment);

    /// <summary>The work was taken away: drop it, unless something is already being carried.</summary>
    void Cancel(Person person, Assignment removed);

    /// <summary>Advances the current activity.</summary>
    void Step(Person person, float dt);
}
