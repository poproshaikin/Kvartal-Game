using System.Text.Json;
using Kvartal.Sim.Snapshots;

namespace Kvartal.Server;

/// <summary>{"tick":1,"people":[[id,x,y],...]}. Arrays instead of objects keep it small.</summary>
public sealed class JsonSnapshotSerializer : ISnapshotSerializer
{
    public byte[] Serialize(Snapshot snapshot) =>
        JsonSerializer.SerializeToUtf8Bytes(new
        {
            tick = snapshot.Tick,
            // Decimeters are enough for drawing.
            people = snapshot.People.Select(p => new object[] { p.Id, MathF.Round(p.X, 1), MathF.Round(p.Y, 1) }),
        });
}
