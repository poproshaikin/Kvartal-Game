namespace Kvartal.Sim.Model;

/// <summary>What one unit of a resource takes up.</summary>
public sealed record ResourceKind(ResourceId Id, double Liters, double Kilograms);

/// <summary>How much can be carried: both limits hold.</summary>
public sealed record CarryLimit(double Liters, double Kilograms);
