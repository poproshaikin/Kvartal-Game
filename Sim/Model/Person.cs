using System.Numerics;

namespace Kvartal.Sim.Model;

public sealed class Person
{
    public required PersonId Id { get; init; }

    /// <summary>Whose person this is; null for a passer-by.</summary>
    public PlayerId? Owner { get; set; }

    /// <summary>Meters from the map origin.</summary>
    public Vector2 Position { get; set; }

    /// <summary>Meters per second.</summary>
    public float Speed { get; set; } = 1.4f;

    /// <summary>Waypoints still ahead.</summary>
    public Queue<Vector2> Path { get; } = new();

    public List<Assignment> Assignments { get; } = new();
    public Activity? Current { get; set; }

    /// <summary>Why there is nothing to do; null while busy.</summary>
    public IdleReason? Idle { get; set; }

    public Stock Cargo { get; } = new();
    public double CarryCapacity { get; set; } = 20;
}
