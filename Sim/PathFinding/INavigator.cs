using System.Numerics;
using Kvartal.Sim.Model;

namespace Kvartal.Sim.PathFinding;

public interface INavigator
{
    /// <summary>Gives the person a path along the streets to the target. False if there is no way.</summary>
    bool TrySend(Person person, Vector2 target);
}
