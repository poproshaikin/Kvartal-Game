using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Kvartal.Sim.Commands;

namespace Kvartal.Server;

public sealed class CommandQueue : ICommandQueue
{
    private readonly ConcurrentQueue<Command> _commands = new();

    public void Push(Command command) => _commands.Enqueue(command);

    public bool TryPop([NotNullWhen(true)] out Command? command) => _commands.TryDequeue(out command);
}
