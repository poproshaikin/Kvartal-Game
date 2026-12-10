namespace Kvartal.Sim.Systems;

public interface IProductionSystem
{
    /// <param name="dt">Game seconds.</param>
    void Step(float dt);
}
