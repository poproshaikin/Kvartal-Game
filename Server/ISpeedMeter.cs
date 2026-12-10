namespace Kvartal.Server;

/// <summary>How fast the game really runs, which may be less than asked for.</summary>
public interface ISpeedMeter
{
    /// <summary>Call once per tick with the game time simulated in it.</summary>
    /// <returns>Game seconds per real second.</returns>
    double Measure(double gameSeconds, int requested);
}
