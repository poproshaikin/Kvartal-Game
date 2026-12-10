using System.Text.Json;
using Kvartal.Sim.Commands;
using Kvartal.Sim.Model;

namespace Kvartal.Server;

public sealed class JsonCommandReader : ICommandReader
{
    private sealed record Message(string? Type, int Speed);

    public Command? Read(ReadOnlySpan<byte> message, PlayerId player)
    {
        try
        {
            var dto = JsonSerializer.Deserialize<Message>(message, JsonSerializerOptions.Web);
            return dto?.Type == "setSpeed" ? new SetSpeed(player, dto.Speed) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
