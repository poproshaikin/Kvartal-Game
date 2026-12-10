using System.Numerics;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;
using Kvartal.Sim.Streets;

namespace Kvartal.Sim.Snapshots;

public sealed class SupplyAreaBuilder(
    World world,
    StreetGraph graph,
    IReachCalculator reach,
    float limitSeconds,
    float walkingSpeed) : ISupplyAreaBuilder
{
    public IReadOnlyList<SupplyArea> Build() =>
        world.Sites.Values
            .Where(s => s.IsHeadquarters && s.Owner is not null)
            .Select(s => new SupplyArea(s.Id.Value, Segments(reach.Reach(s.Position, limitSeconds))))
            .ToArray();

    private List<float> Segments(IReadOnlyDictionary<int, float> times)
    {
        var segments = new List<float>();
        foreach (var (node, time) in times)
        {
            var from = graph.Nodes[node].Position;
            foreach (var edge in graph.Nodes[node].Edges)
            {
                var to = graph.Nodes[edge.To].Position;
                if (times.ContainsKey(edge.To))
                {
                    // Both ends are inside: draw the street once.
                    if (node < edge.To)
                    {
                        Add(segments, from, to);
                    }
                }
                else
                {
                    // The limit runs out part of the way along.
                    var share = (limitSeconds - time) * walkingSpeed / edge.Length;
                    Add(segments, from, Vector2.Lerp(from, to, Math.Clamp(share, 0, 1)));
                }
            }
        }

        return segments;
    }

    private static void Add(List<float> segments, Vector2 a, Vector2 b) =>
        segments.AddRange([MathF.Round(a.X, 1), MathF.Round(a.Y, 1), MathF.Round(b.X, 1), MathF.Round(b.Y, 1)]);
}
