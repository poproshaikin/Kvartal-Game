using System.Numerics;
using System.Text.Json;

namespace Kvartal.Sim.Quarters;

/// <summary>Reads the quarters of a map.json (see maps/FORMAT.md).</summary>
public sealed class QuarterLoader : IQuarterLoader
{
    private sealed record MapDto(QuarterDto[] Quarters);

    private sealed record QuarterDto(int Id, float X, float Y, int Pop);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
    };

    public IReadOnlyList<Quarter> Load(Stream map)
    {
        var dto = JsonSerializer.Deserialize<MapDto>(map, JsonOptions)
                  ?? throw new InvalidDataException("Map is empty.");
        return dto.Quarters.Select(q => new Quarter(q.Id, new Vector2(q.X, q.Y), q.Pop)).ToArray();
    }
}
