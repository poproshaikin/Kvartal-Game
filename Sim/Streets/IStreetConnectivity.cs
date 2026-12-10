namespace Kvartal.Sim.Streets;

public interface IStreetConnectivity
{
    /// <summary>Whether there is any way along the streets between two nodes.</summary>
    bool AreConnected(int a, int b);
}
