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

    /// <summary>Times the walking speed: above 1 while running.</summary>
    public float Pace { get; set; } = 1;

    public Reaction OnThreat { get; set; } = Reaction.Give;

    public const double FullHealth = 100;

    /// <summary>Zero is death.</summary>
    public double Health { get; set; } = FullHealth;

    /// <summary>Badly hurt: slow, runs from fights and goes home to lie down.</summary>
    public bool Wounded => Health < FullHealth / 2;

    /// <summary>Whose things are being carried off, if any were taken by force.</summary>
    public PlayerId? Looted { get; set; }

    /// <summary>Seconds until the next strike.</summary>
    public double StrikeIn { get; set; }

    /// <summary>What is carried in the hands, when no vehicle is driven.</summary>
    public Stock Hands { get; } = new();

    /// <summary>The vehicle this person drives, if any. It moves with them and holds what they transport.</summary>
    public Vehicle? Driving { get; set; }

    /// <summary>Where what this person transports lies: in the vehicle they drive, otherwise in the hands.</summary>
    public Stock Cargo => Driving?.Stock ?? Hands;

    /// <summary>What these hands can carry; a vehicle changes it.</summary>
    public CarryLimit Limit { get; set; } = new(40, 20);
}
