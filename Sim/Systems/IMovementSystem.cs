namespace Kvartal.Sim.Systems;

public interface IMovementSystem
{
    /// <param name="dt">Game seconds.</param>
    void Step(float dt);
}
