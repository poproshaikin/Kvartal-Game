namespace Kvartal.Sim.Model;

/// <summary>A kind of job a person can be assigned to.</summary>
public abstract record Work
{
    /// <summary>A direct order that is over once done, as opposed to standing work.</summary>
    public virtual bool OneOff => true;
}

public sealed record Haul(RouteId Route, ResourceId Resource) : Work
{
    public override bool OneOff => false;
}

/// <summary>One-off: catch up with somebody and take what they carry.</summary>
public sealed record Rob(PersonId Victim) : Work;

/// <summary>Standing work: be at a guard post. Never finishes.</summary>
public sealed record Guard(SiteId Post) : Work
{
    public override bool OneOff => false;
}

/// <summary>One-off: go to a standing vehicle and take it.</summary>
public sealed record TakeVehicle(VehicleId Vehicle) : Work;

/// <summary>One-off: take a vehicle to a site and park it there. Its load stays untouched.</summary>
public sealed record Drive(VehicleId Vehicle, SiteId To) : Work;

/// <summary>One-off: move this much by hand between two places, either of which may be a parked vehicle.</summary>
/// <param name="Amount">What is still left to move.</param>
public sealed record Carry(Place From, Place To, ResourceId Resource, double Amount) : Work;

/// <summary>One-off: repair a broken site until it works.</summary>
public sealed record Repair(SiteId Site) : Work;

/// <param name="Priority">1 is the most important.</param>
public sealed record Assignment(AssignmentId Id, Work Work, int Priority);

/// <summary>A one-off order: bring this much and be done.</summary>
/// <param name="From">Null to take it wherever it can be found.</param>
/// <param name="Amount">What is still left to bring.</param>
public sealed record Deliver(SiteId? From, SiteId To, ResourceId Resource, double Amount) : Work;
