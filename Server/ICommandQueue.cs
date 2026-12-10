using System.Diagnostics.CodeAnalysis;
using Kvartal.Sim.Commands;

namespace Kvartal.Server;

/// <summary>Carries commands from the sockets to the game loop.</summary>
public interface ICommandQueue
{
    void Push(Command command);
    bool TryPop([NotNullWhen(true)] out Command? command);
}
