using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

public sealed class LoadCalculator(World world) : ILoadCalculator
{
    // Pushing a vehicle, what it holds is the limit.
    public double Room(Person person, ResourceId resource) =>
        Room(person.Cargo, person.Driving?.Limit ?? person.Limit, resource);

    public double Room(Vehicle vehicle, ResourceId resource) => Room(vehicle.Stock, vehicle.Limit, resource);

    private double Room(Stock held, CarryLimit limit, ResourceId resource)
    {
        double liters = 0, kilograms = 0;
        foreach (var (id, amount) in held.Amounts)
        {
            liters += amount * world.Resources[id].Liters;
            kilograms += amount * world.Resources[id].Kilograms;
        }

        var kind = world.Resources[resource];
        return Math.Max(0, Math.Min(
            (limit.Liters - liters) / kind.Liters,
            (limit.Kilograms - kilograms) / kind.Kilograms));
    }
}
