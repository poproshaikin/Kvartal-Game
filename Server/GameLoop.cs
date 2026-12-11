using System.Diagnostics;
using Kvartal.Sandbox;
using Kvartal.Sim;
using Kvartal.Sim.Brains;
using Kvartal.Sim.Commands;
using Kvartal.Sim.Snapshots;

namespace Kvartal.Server;

/// <summary>The only thread that touches the world.</summary>
public sealed class GameLoop(
    IWanderSystem wander,
    Simulation simulation,
    ISnapshotBuilder snapshots,
    ISnapshotSerializer serializer,
    IClientHub clients,
    ICommandQueue commands,
    IGameClock clock,
    ICommandHandler handler,
    ISpeedMeter meter,
    IAreaPublisher areas,
    IReadOnlyList<IBrain> brains) : BackgroundService
{
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(100);

    // Simulation may take this much of a tick; the rest is for the snapshot.
    private static readonly TimeSpan Budget = TimeSpan.FromMilliseconds(80);

    // Fine steps at watching speeds, coarse ones when fast-forwarding.
    private const int FineUpToSpeed = 10;
    private const float FineStep = 0.1f;
    private const float CoarseStep = 1f;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Tick);
        for (long tick = 1; await timer.WaitForNextTickAsync(stoppingToken); tick++)
        {
            while (commands.TryPop(out var command))
            {
                Apply(command);
            }

            var simulated = Advance(clock.Speed);
            var actual = meter.Measure(simulated, clock.Speed);
            areas.Refresh();
            clients.Broadcast(serializer.Serialize(snapshots.Build(tick), clock.Speed, actual, areas.Version));
        }
    }

    /// <returns>Game seconds simulated, less than asked if the machine cannot keep up.</returns>
    private double Advance(int speed)
    {
        var dt = speed <= FineUpToSpeed ? FineStep : CoarseStep;
        var steps = (int)Math.Round(speed * Tick.TotalSeconds / dt);
        var start = Stopwatch.GetTimestamp();
        var done = 0;

        // What does not fit is dropped, not owed: a debt would only grow.
        while (done < steps && Stopwatch.GetElapsedTime(start) < Budget)
        {
            wander.Step();
            // Computer players give their commands before the world moves, as the human one does.
            foreach (var brain in brains)
            {
                brain.Think(dt);
            }

            simulation.Step(dt);
            done++;
        }

        return done * (double)dt;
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
