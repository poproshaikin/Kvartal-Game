namespace Kvartal.Sim.Brains;

/// <summary>A computer player: looks at the world and gives commands, like a person at the screen.</summary>
public interface IBrain
{
    /// <param name="dt">Game seconds since the last call.</param>
    void Think(float dt);
}
