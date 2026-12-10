using Kvartal.Sandbox;
using Kvartal.Sim;
using Kvartal.Sim.Snapshots;

namespace Kvartal.Server;

/// <summary>The only thread that touches the world.</summary>
/// <param name="speed">Simulation steps per real tick. Fixed until there are commands to change it.</param>
public sealed class GameLoop(
    IWanderSystem wander,
    IThirstSystem thirst,
    Simulation simulation,
    ISnapshotBuilder snapshots,
    ISnapshotSerializer serializer,
    IClientHub clients,
    int speed) : BackgroundService
{
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(100);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Step);
        var dt = (float)Step.TotalSeconds;
        for (long tick = 1; await timer.WaitForNextTickAsync(stoppingToken); tick++)
        {
            // Faster time means more steps of the same size, not longer ones.
            for (var i = 0; i < speed; i++)
            {
                wander.Step();
                simulation.Step(dt);
                thirst.Step(dt);
            }

            clients.Broadcast(serializer.Serialize(snapshots.Build(tick)));
        }
    }
}
