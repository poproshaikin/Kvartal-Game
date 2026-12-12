using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

public interface ILoadCalculator
{
    /// <summary>How many units still fit on top of what is already carried.</summary>
    double Room(Person person, ResourceId resource);

    /// <summary>How many units still fit into the vehicle.</summary>
    double Room(Vehicle vehicle, ResourceId resource);
}
