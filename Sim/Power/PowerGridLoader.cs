using System.Numerics;
using System.Text.Json;
using Kvartal.Sim.Model;
using Kvartal.Sim.Quarters;

namespace Kvartal.Sim.Power;

/// <summary>
/// Reads the substations from the points of interest of a map.json. A substation's site id is FirstSiteId plus
/// its place among them, so the client can tell which is which from the same file.
/// </summary>
public sealed class PowerGridLoader : IPowerGridLoader
{
    public const int FirstSiteId = 1000;

    private sealed record MapDto(PoiDto[] Pois);

    private sealed record PoiDto(string Kind, float X, float Y);

    public IReadOnlyList<Site> Load(
        Stream map, IReadOnlyList<Quarter> quarters, IReadOnlyList<ResourceAmount> needs, double repairSeconds)
    {
        var dto = JsonSerializer.Deserialize<MapDto>(map, JsonSerializerOptions.Web)
                  ?? throw new InvalidDataException("Map is empty.");
        var positions = dto.Pois.Where(p => p.Kind == "substation").Select(p => new Vector2(p.X, p.Y)).ToArray();
        if (positions.Length == 0)
        {
            return [];
        }

        var supplied = positions.Select(_ => new List<int>()).ToArray();
        foreach (var quarter in quarters)
        {
            var nearest = Enumerable.Range(0, positions.Length)
                .MinBy(i => Vector2.DistanceSquared(positions[i], quarter.Position));
            supplied[nearest].Add(quarter.Id);
        }

        return positions
            .Select((position, i) => new Site
            {
                Id = new SiteId(FirstSiteId + i),
                Kind = "substation",
                Position = position,
                Repair = new RepairJob { Needs = needs, Seconds = repairSeconds },
                Power = new PowerSupply(supplied[i]),
            })
            .ToArray();
    }
}
