using System.Numerics;

namespace Kvartal.Sim.Model;

public sealed class Person
{
    public required PersonId Id { get; init; }

    /// <summary>Meters from the map origin.</summary>
    public Vector2 Position { get; set; }

    /// <summary>Meters per second.</summary>
    public float Speed { get; set; } = 1.4f;

    /// <summary>Waypoints still ahead.</summary>
    public Queue<Vector2> Path { get; } = new();
}
