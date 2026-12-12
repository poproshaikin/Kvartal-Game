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

    /// <summary>The vehicle the work needs is being driven.</summary>
    VehicleBusy,
}
