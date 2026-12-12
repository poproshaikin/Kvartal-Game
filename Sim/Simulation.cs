using Kvartal.Sim.Brains;
using Kvartal.Sim.Commands;
using Kvartal.Sim.Systems;

namespace Kvartal.Sim;

/// <summary>
/// The whole game: commands go in, and one step moves the world, computer players included. Whoever runs it
/// only keeps the time and passes the players' commands.
/// </summary>
public sealed class Simulation(
    ICommandHandler commands,
    IReadOnlyList<IBrain> brains,
    IHealthSystem health,
    IGuardSystem guard,
    IWorkSystem work,
    IMovementSystem movement,
    IVehicleSystem vehicles,
    IProductionSystem production,
    IConsumptionSystem consumption,
    IInfluenceSystem influence)
{
    /// <summary>Takes a player's command. Works on a paused game too.</summary>
    public void Apply(Command command) => commands.Handle(command);

    /// <param name="dt">Game seconds.</param>
    public void Step(float dt)
    {
        // Computer players give their commands before the world moves, as the human ones do.
        foreach (var brain in brains)
        {
            brain.Think(dt);
        }

        health.Step(dt);
        guard.Step();
        work.Step(dt);
        movement.Step(dt);
        vehicles.Step();
        production.Step(dt);
        consumption.Step(dt);
        influence.Step(dt);
    }
}
