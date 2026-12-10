namespace Kvartal.Sim.Model;

public readonly record struct CommunityId(int Value);

/// <summary>The people living in one quarter of the map. Residents are a number, not individual people.</summary>
public sealed class Community
{
    public required CommunityId Id { get; init; }
    public required int QuarterId { get; init; }
    public int Residents { get; set; }

    /// <summary>The site the residents take supplies from.</summary>
    public required SiteId SupplyPoint { get; init; }

    /// <summary>Points each player has earned or lost by each kind of deed.</summary>
    public Dictionary<(PlayerId Player, DeedKind Kind), double> Memory { get; } = new();
}
