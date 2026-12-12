using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

public sealed class VehicleSystem(World world) : IVehicleSystem
{
    // Amounts are fractional, so "empty" needs a tolerance.
    private const double Negligible = 1e-6;

    public void Step()
    {
        foreach (var driver in world.People.Values.Where(p => p.Driving is not null))
        {
            var vehicle = driver.Driving!;
            vehicle.Position = driver.Position;
            if (vehicle.Leaving && vehicle.Stock.Amounts.Values.Sum() <= Negligible)
            {
                driver.Driving = null;
                vehicle.Leaving = false;
            }
        }
    }
}
