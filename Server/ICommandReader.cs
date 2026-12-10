using Kvartal.Sim.Commands;
using Kvartal.Sim.Model;

namespace Kvartal.Server;

public interface ICommandReader
{
    /// <summary>Null if the message is not a command we understand.</summary>
    /// <param name="player">Set by the server: a client cannot speak for someone else.</param>
    Command? Read(ReadOnlySpan<byte> message, PlayerId player);
}
