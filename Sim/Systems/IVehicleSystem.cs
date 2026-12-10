namespace Kvartal.Sim.Systems;

public interface IVehicleSystem
{
    /// <summary>Held vehicles move with their holders and are left when asked to.</summary>
    void Step();
}
