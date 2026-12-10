using System.Numerics;

namespace Kvartal.Sim.Model;

public readonly record struct VehicleId(int Value);

/// <summary>A thing in the world that lets a person carry more: a cart for now.</summary>
public sealed class Vehicle
{
    public required VehicleId Id { get; init; }

    /// <summary>What sort it is, e.g. "cart".</summary>
    public required string Kind { get; init; }

    public required CarryLimit Limit { get; init; }
    public PlayerId? Owner { get; init; }

    /// <summary>Where it stands, or where it is being pushed.</summary>
    public Vector2 Position { get; set; }

    /// <summary>Null while it stands.</summary>
    public PersonId? Holder { get; set; }

    /// <summary>The holder is to leave it as soon as their hands are free of cargo.</summary>
    public bool Leaving { get; set; }
}
