using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

public sealed class LoadCalculator(World world) : ILoadCalculator
{
    public double Room(Person person, ResourceId resource)
    {
        double liters = 0, kilograms = 0;
        foreach (var (id, amount) in person.Cargo.Amounts)
        {
            liters += amount * world.Resources[id].Liters;
            kilograms += amount * world.Resources[id].Kilograms;
        }

        // Pushing a vehicle, what it holds is the limit.
        var limit = world.Vehicles.Values.FirstOrDefault(v => v.Holder == person.Id)?.Limit ?? person.Limit;

        var kind = world.Resources[resource];
        return Math.Max(0, Math.Min(
            (limit.Liters - liters) / kind.Liters,
            (limit.Kilograms - kilograms) / kind.Kilograms));
    }
}
