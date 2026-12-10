namespace Kvartal.Sim.Model;

/// <summary>A recipe: one batch turns inputs into outputs.</summary>
public sealed record Production
{
    public Production(IReadOnlyList<ResourceAmount> inputs, IReadOnlyList<ResourceAmount> outputs, double seconds)
    {
        // A batch that takes no time would never let the step end.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        Inputs = inputs;
        Outputs = outputs;
        Seconds = seconds;
    }

    public IReadOnlyList<ResourceAmount> Inputs { get; }
    public IReadOnlyList<ResourceAmount> Outputs { get; }

    /// <summary>Game seconds per batch.</summary>
    public double Seconds { get; }
}
