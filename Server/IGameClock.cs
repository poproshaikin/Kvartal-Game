namespace Kvartal.Server;

public interface IGameClock
{
    /// <summary>Simulation steps per real tick; 0 is pause.</summary>
    int Speed { get; }

    void SetSpeed(int speed);
}
