using Kvartal.Sandbox;
using Kvartal.Sim;
using Kvartal.Sim.Commands;
using Kvartal.Sim.Snapshots;

namespace Kvartal.Server;

/// <summary>The only thread that touches the world.</summary>
public sealed class GameLoop(
    IWanderSystem wander,
    IThirstSystem thirst,
    Simulation simulation,
    ISnapshotBuilder snapshots,
    ISnapshotSerializer serializer,
    IClientHub clients,
    ICommandQueue commands,
    IGameClock clock,
    ICommandHandler handler) : BackgroundService
{
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(100);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Step);
        var dt = (float)Step.TotalSeconds;
        for (long tick = 1; await timer.WaitForNextTickAsync(stoppingToken); tick++)
        {
            while (commands.TryPop(out var command))
            {
                Apply(command);
            }

            // Faster time means more steps of the same size, not longer ones.
            for (var i = 0; i < clock.Speed; i++)
            {
                wander.Step();
                simulation.Step(dt);
                thirst.Step(dt);
            }

            clients.Broadcast(serializer.Serialize(snapshots.Build(tick), clock.Speed));
        }
    }

    private void Apply(Command command)
    {
        // Time is the server's business; the rest changes the world and goes to the simulation.
        if (command is SetSpeed setSpeed)
        {
            clock.SetSpeed(setSpeed.Speed);
        }
        else
        {
            handler.Handle(command);
        }
    }
}
