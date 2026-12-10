using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

public sealed class VehicleSystem(World world) : IVehicleSystem
{
    // Amounts are fractional, so "empty" needs a tolerance.
    private const double Negligible = 1e-6;

    public void Step()
    {
        foreach (var vehicle in world.Vehicles.Values)
        {
            if (vehicle.Holder is not { } id)
            {
                continue;
            }

            var holder = world.People[id];
            vehicle.Position = holder.Position;
            if (vehicle.Leaving && holder.Cargo.Amounts.Values.Sum() <= Negligible)
            {
                vehicle.Holder = null;
                vehicle.Leaving = false;
            }
        }
    }
}
