namespace Kvartal.Sim.Model;

/// <summary>What a person does when somebody comes to rob them.</summary>
public enum Reaction
{
    Give,
    Flee,
    Fight,
}

/// <param name="Reach">Close enough to threaten, meters.</param>
/// <param name="Alarm">How close a robber gets before someone who flees starts running, meters.</param>
/// <param name="ThreatSeconds">How long the threat lasts before the load is taken or blows begin.</param>
/// <param name="Chase">A robber gives up when the victim gets this far, meters.</param>
/// <param name="ChasePace">Times the walking speed.</param>
/// <param name="FleePace">Times the walking speed, running with a load.</param>
public sealed record RobberyRules(
    float Reach, float Alarm, double ThreatSeconds, float Chase, float ChasePace, float FleePace);

/// <param name="Damage">Health taken by one bare-handed hit, out of 100.</param>
/// <param name="Interval">Seconds between strikes.</param>
/// <param name="Support">People this close count as being in the same fight, meters.</param>
public sealed record MeleeRules(float Reach, double Damage, double Interval, double HitChance, float Support);
