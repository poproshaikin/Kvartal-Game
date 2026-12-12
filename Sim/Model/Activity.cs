using System.Numerics;

namespace Kvartal.Sim.Model;

/// <summary>
/// How hard it is to tear a person away from an activity: a new one replaces the current one only when it is
/// strictly more urgent. Declared in ascending order.
/// </summary>
public enum Urgency
{
    /// <summary>Ordinary work: hauling, repairs, standing at a post.</summary>
    Routine,

    /// <summary>Hurt and heading home to heal.</summary>
    Injury,

    /// <summary>Went on their own after a robber, or is robbing.</summary>
    Initiative,

    Fight,

    /// <summary>Running from danger; stronger than fighting, so the scared do not turn back.</summary>
    Flight,

    /// <summary>Caught: cannot do anything else.</summary>
    Held,

    /// <summary>The player's word.</summary>
    Order,
}

/// <summary>What a person is doing right now.</summary>
public abstract record Activity
{
    public abstract Urgency Urgency { get; }
}

/// <summary>Bringing something from one place to another, for standing hauling or a one-off delivery.</summary>
/// <param name="From">Chosen when the trip starts.</param>
public sealed record Carrying(AssignmentId Assignment, Place From, Place To, ResourceId Resource, HaulStage Stage)
    : Activity
{
    public override Urgency Urgency => Urgency.Routine;
}

public sealed record Fetching(AssignmentId Assignment, VehicleId Vehicle) : Activity
{
    public override Urgency Urgency => Urgency.Routine;
}

/// <summary>Going for a vehicle, then taking it to where it is to be parked.</summary>
public sealed record Relocating(AssignmentId Assignment, VehicleId Vehicle, SiteId To) : Activity
{
    public override Urgency Urgency => Urgency.Routine;
}

/// <param name="Threatening">How long the victim has been held, seconds.</param>
public sealed record Robbing(AssignmentId Assignment, PersonId Victim, double Threatening) : Activity
{
    public override Urgency Urgency => Urgency.Initiative;
}

/// <summary>Held by a robber.</summary>
public sealed record Threatened(PersonId By) : Activity
{
    public override Urgency Urgency => Urgency.Held;
}

/// <summary>Running home.</summary>
/// <param name="From">Stops as soon as this one gives up; null runs all the way.</param>
public sealed record Fleeing(PersonId? From) : Activity
{
    public override Urgency Urgency => Urgency.Flight;
}

/// <summary>Ordered somewhere: walks there and stays until released.</summary>
public sealed record Moving : Activity
{
    public override Urgency Urgency => Urgency.Order;
}

/// <summary>Ordered to beat somebody. Neither fear nor habit interferes.</summary>
public sealed record Attacking(PersonId Target) : Activity
{
    public override Urgency Urgency => Urgency.Order;
}

/// <summary>Went on their own after a robber they noticed.</summary>
/// <param name="Post">Where to return.</param>
/// <param name="Holding">Was waiting under orders and goes back to that.</param>
public sealed record Intercepting(PersonId Target, Vector2 Post, bool Holding) : Activity
{
    public override Urgency Urgency => Urgency.Initiative;
}

/// <summary>On the way to a guard post, or standing there.</summary>
/// <param name="LookIn">Seconds until looking for more important work.</param>
public sealed record Guarding(AssignmentId Assignment, SiteId Post, double LookIn) : Activity
{
    public override Urgency Urgency => Urgency.Routine;
}

/// <summary>Beating off whoever is robbing or attacking nearby.</summary>
public sealed record Fighting : Activity
{
    public override Urgency Urgency => Urgency.Fight;
}

/// <summary>Badly hurt: goes home and stays until healed.</summary>
public sealed record Recovering : Activity
{
    public override Urgency Urgency => Urgency.Injury;
}

/// <param name="From">Where something is being fetched, on the way to it.</param>
/// <param name="Resource">What is being fetched there.</param>
public sealed record Repairing(
    AssignmentId Assignment, SiteId Site, SiteId? From, ResourceId? Resource, RepairStage Stage) : Activity
{
    public override Urgency Urgency => Urgency.Routine;
}

public enum RepairStage
{
    ToSource,
    ToSite,

    /// <summary>Walking to the site, then working on it.</summary>
    Working,
}

public enum HaulStage
{
    ToSource,
    ToDestination,
}
