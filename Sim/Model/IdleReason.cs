namespace Kvartal.Sim.Model;

public enum IdleReason
{
    NoAssignments,
    NoTarget,
    EnoughStock,
    SourceEmpty,
    NoPath,
    NoRoom,
    NoMaterials,
}
