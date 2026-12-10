namespace Kvartal.Sim;

/// <summary>One world step: systems are called here, in order.</summary>
public sealed class Simulation
{
    private readonly World _world = new();
    private readonly MovementSystem _movement = new();

    /// <param name="dt">Game seconds.</param>
    public void Step(float dt)
    {
        _movement.Step(_world, dt);
    }
}
