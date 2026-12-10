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

        var kind = world.Resources[resource];
        return Math.Max(0, Math.Min(
            (person.Limit.Liters - liters) / kind.Liters,
            (person.Limit.Kilograms - kilograms) / kind.Kilograms));
    }
}
