namespace Kvartal.Sim.Streets;

public interface IStreetGraphLoader
{
    StreetGraph Load(Stream map);
}
