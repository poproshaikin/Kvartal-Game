using Kvartal.Sandbox;
using Kvartal.Sim;
using Kvartal.Sim.Snapshots;

namespace Kvartal.Server;

/// <summary>The only thread that touches the world.</summary>
public sealed class GameLoop(
    IWanderSystem wander,
    Simulation simulation,
    ISnapshotBuilder snapshots,
    ISnapshotSerializer serializer,
    IClientHub clients) : BackgroundService
{
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(100);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Step);
        for (long tick = 1; await timer.WaitForNextTickAsync(stoppingToken); tick++)
        {
            wander.Step();
            simulation.Step((float)Step.TotalSeconds);
            clients.Broadcast(serializer.Serialize(snapshots.Build(tick)));
        }
    }
}
