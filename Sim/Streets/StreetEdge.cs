namespace Kvartal.Sim.Streets;

/// <summary>A straight piece of road, stored at the node it starts from.</summary>
/// <param name="To">Index of the destination node in <see cref="StreetGraph.Nodes"/>.</param>
/// <param name="Length">Meters.</param>
public readonly record struct StreetEdge(int To, float Length);
