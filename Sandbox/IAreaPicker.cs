using System.Numerics;

namespace Kvartal.Sandbox;

public interface IAreaPicker
{
    /// <summary>Street nodes around a point that are all reachable from one another.</summary>
    IReadOnlyList<int> Pick(Vector2 center, float radius);
}
