namespace Kvartal.Sim;

public interface IStreetGraphLoader
{
    StreetGraph Load(Stream map);
}
