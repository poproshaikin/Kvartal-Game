using System.Text.Json;
using System.Text.Json.Serialization;
using Kvartal.Sim.Snapshots;

namespace Kvartal.Server;

/// <summary>People go as [id,x,y] arrays to keep the message small; the rest as plain objects.</summary>
public sealed class JsonSnapshotSerializer : ISnapshotSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public byte[] Serialize(Snapshot snapshot, int speed, double actualSpeed, int areaVersion) =>
        JsonSerializer.SerializeToUtf8Bytes(new
        {
            snapshot.Tick,
            Speed = speed,
            ActualSpeed = Math.Round(actualSpeed, 1),
            AreaVersion = areaVersion,
            // Decimeters are enough for drawing.
            People = snapshot.People.Select(p => new object[] { p.Id, MathF.Round(p.X, 1), MathF.Round(p.Y, 1) }),
            snapshot.Sites,
            snapshot.Routes,
            snapshot.Workers,
            snapshot.Communities,
            snapshot.Substations,
            snapshot.Vehicles,
        }, Options);
}
