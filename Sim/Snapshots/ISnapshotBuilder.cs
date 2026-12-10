namespace Kvartal.Sim.Snapshots;

public interface ISnapshotBuilder
{
    Snapshot Build(long tick);
}
