namespace Kvartal.Sim;

public interface IMovementSystem
{
    /// <param name="dt">Game seconds.</param>
    void Step(float dt);
}
