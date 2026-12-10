using Kvartal.Sim.Snapshots;

namespace Kvartal.Server;

public interface ISnapshotSerializer
{
    byte[] Serialize(Snapshot snapshot, int speed, double actualSpeed, int areaVersion);
}
