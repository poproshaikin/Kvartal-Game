namespace Kvartal.Sim.Model;

/// <summary>How much of a resource a site wants to hold.</summary>
public sealed class StockTarget
{
    /// <summary>Below this, restocking starts.</summary>
    public required double Low { get; set; }

    /// <summary>Restocking goes on until this much.</summary>
    public required double Enough { get; set; }

    /// <summary>Whether restocking is going on now.</summary>
    public bool Needed { get; set; }
}
