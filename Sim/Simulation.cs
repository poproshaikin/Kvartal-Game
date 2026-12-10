namespace Kvartal.Sim;

/// <summary>One world step: systems are called here, in order.</summary>
public sealed class Simulation
{
    private readonly MovementSystem _movement;

    public Simulation(World world)
    {
        _movement = new MovementSystem(world);
    }

    /// <param name="dt">Game seconds.</param>
    public void Step(float dt)
    {
        _movement.Step(dt);
    }
}
