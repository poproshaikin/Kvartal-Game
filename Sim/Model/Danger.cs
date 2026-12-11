namespace Kvartal.Sim.Model;

/// <summary>What a person does when somebody comes to rob them.</summary>
public enum Reaction
{
    Give,
    Flee,
}

/// <param name="Reach">Close enough to threaten, meters.</param>
/// <param name="Alarm">How close a robber gets before someone who flees starts running, meters.</param>
/// <param name="ThreatSeconds">How long the threat lasts before the load is taken.</param>
/// <param name="Chase">A robber gives up when the victim gets this far, meters.</param>
/// <param name="ChasePace">Times the walking speed.</param>
/// <param name="FleePace">Times the walking speed, running with a load.</param>
public sealed record RobberyRules(
    float Reach, float Alarm, double ThreatSeconds, float Chase, float ChasePace, float FleePace);
