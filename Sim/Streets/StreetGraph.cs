namespace Kvartal.Sim.Streets;

/// <summary>Street network from the map. Never changes during the game.</summary>
public sealed class StreetGraph
{
    /// <summary>A node's id is its index here.</summary>
    public required StreetNode[] Nodes { get; init; }
}
