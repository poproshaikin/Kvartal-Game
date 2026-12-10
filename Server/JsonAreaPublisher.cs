using System.Text.Json;
using Kvartal.Sim.Model;
using Kvartal.Sim.Snapshots;

namespace Kvartal.Server;

public sealed class JsonAreaPublisher(World world, ISupplyAreaBuilder builder) : IAreaPublisher
{
    private volatile byte[] _json = "[]"u8.ToArray();
    private string _builtFor = "";

    public int Version { get; private set; }

    public byte[] Json => _json;

    public void Refresh()
    {
        // Streets do not change yet, so only the headquarters matter.
        var headquarters = string.Join(
            ';',
            world.Sites.Values.Where(s => s.IsHeadquarters && s.Owner is not null).Select(s => $"{s.Id}{s.Position}"));
        if (headquarters == _builtFor)
        {
            return;
        }

        _builtFor = headquarters;
        _json = JsonSerializer.SerializeToUtf8Bytes(builder.Build(), JsonSerializerOptions.Web);
        Version++;
    }
}
