using System.Numerics;

namespace Kvartal.Sim.Model;

public readonly record struct VehicleId(int Value);

/// <summary>
/// A thing in the world that lets a person carry more: a cart for now. It is its own entity with its own stock;
/// a person drives it (<see cref="Person.Driving"/>) and it moves with them.
/// </summary>
public sealed class Vehicle
{
    public required VehicleId Id { get; init; }

    /// <summary>What sort it is, e.g. "cart".</summary>
    public required string Kind { get; init; }

    public required CarryLimit Limit { get; init; }
    public PlayerId? Owner { get; init; }

    /// <summary>What it carries.</summary>
    public Stock Stock { get; } = new();

    /// <summary>Where it stands, or where it is being pushed.</summary>
    public Vector2 Position { get; set; }

    /// <summary>The driver is to leave it as soon as it is empty.</summary>
    public bool Leaving { get; set; }
}
