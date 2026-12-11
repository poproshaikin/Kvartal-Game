using Kvartal.Sim.Systems;

namespace Kvartal.Sim;

/// <summary>One world step: systems are called here, in order.</summary>
public sealed class Simulation(
    IHealthSystem health,
    IGuardSystem guard,
    IWorkSystem work,
    IMovementSystem movement,
    IVehicleSystem vehicles,
    IProductionSystem production,
    IConsumptionSystem consumption,
    IInfluenceSystem influence)
{
    /// <param name="dt">Game seconds.</param>
    public void Step(float dt)
    {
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
