using System.Numerics;

namespace Kvartal.Sim.Streets;

/// <summary>A point on the street network.</summary>
/// <param name="Position">Meters from the map origin.</param>
/// <param name="Edges">Where one can walk from here.</param>
public readonly record struct StreetNode(Vector2 Position, StreetEdge[] Edges);
