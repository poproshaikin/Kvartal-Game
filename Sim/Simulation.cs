using Kvartal.Sim.Systems;

namespace Kvartal.Sim;

/// <summary>One world step: systems are called here, in order.</summary>
public sealed class Simulation(IMovementSystem movement, IProductionSystem production)
{
    /// <param name="dt">Game seconds.</param>
    public void Step(float dt)
    {
        movement.Step(dt);
        production.Step(dt);
    }
}
