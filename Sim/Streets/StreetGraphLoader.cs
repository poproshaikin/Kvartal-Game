using System.Numerics;
using System.Text.Json;

namespace Kvartal.Sim.Streets;

/// <summary>Builds the street graph from the roads of a map.json (see maps/FORMAT.md).</summary>
public sealed class StreetGraphLoader : IStreetGraphLoader
{
    private sealed record MapDto(RoadDto[] Roads);

    private sealed record RoadDto(float[][] Line);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
    };

    public StreetGraph Load(Stream map)
    {
        var dto = JsonSerializer.Deserialize<MapDto>(map, JsonOptions)
                  ?? throw new InvalidDataException("Map is empty.");

        // Roads that cross share a point with identical coordinates, which becomes one node.
        var indices = new Dictionary<Vector2, int>();
        var positions = new List<Vector2>();
        var neighbours = new List<HashSet<int>>();

        int NodeAt(float[] point)
        {
            var position = new Vector2(point[0], point[1]);
            if (!indices.TryGetValue(position, out var index))
            {
                index = positions.Count;
                indices.Add(position, index);
                positions.Add(position);
                neighbours.Add([]);
            }

            return index;
        }

        foreach (var road in dto.Roads)
        {
            for (var i = 1; i < road.Line.Length; i++)
            {
                var from = NodeAt(road.Line[i - 1]);
                var to = NodeAt(road.Line[i]);
                if (from == to)
                {
                    continue;
                }

                // Walkable both ways: one-way rules do not apply to people on foot.
                neighbours[from].Add(to);
                neighbours[to].Add(from);
            }
        }

        var nodes = new StreetNode[positions.Count];
        for (var i = 0; i < nodes.Length; i++)
        {
            var edges = neighbours[i]
                .Select(to => new StreetEdge(to, Vector2.Distance(positions[i], positions[to])))
                .ToArray();
            nodes[i] = new StreetNode(positions[i], edges);
        }

        return new StreetGraph { Nodes = nodes };
    }
}
