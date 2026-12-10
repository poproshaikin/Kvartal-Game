using System.Numerics;

namespace Kvartal.Sandbox;

public interface IWaterDemo
{
    /// <summary>Adds a pump, a headquarters, a route between them and people hauling along it.</summary>
    void Build(Vector2 pump, Vector2 headquarters, int haulers);
}
