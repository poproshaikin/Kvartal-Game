namespace Kvartal.Server;

/// <summary>
/// Supply areas are big and change rarely, so they stay out of the snapshots: a snapshot carries the version,
/// and the client fetches the areas when it changes.
/// </summary>
public interface IAreaPublisher
{
    int Version { get; }

    /// <summary>The latest areas, safe to read from any thread.</summary>
    byte[] Json { get; }

    /// <summary>Rebuilds if needed. Only the game loop may call this.</summary>
    void Refresh();
}
