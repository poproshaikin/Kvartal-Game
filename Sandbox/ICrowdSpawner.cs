namespace Kvartal.Sandbox;

public interface ICrowdSpawner
{
    /// <summary>Adds people standing on random nodes of the area.</summary>
    void Spawn(int count, IReadOnlyList<int> area);
}
