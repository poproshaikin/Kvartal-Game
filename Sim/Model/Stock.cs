namespace Kvartal.Sim.Model;

/// <summary>How much of each resource lies somewhere.</summary>
public sealed class Stock
{
    private readonly Dictionary<ResourceId, double> _amounts = new();

    public IReadOnlyDictionary<ResourceId, double> Amounts => _amounts;

    public double Get(ResourceId id) => _amounts.GetValueOrDefault(id);

    /// <summary>How much fits at most. No entry means no limit.</summary>
    public Dictionary<ResourceId, double> Capacity { get; } = new();

    public double Room(ResourceId id) =>
        Capacity.TryGetValue(id, out var capacity) ? Math.Max(0, capacity - Get(id)) : double.PositiveInfinity;

    /// <returns>How much actually fit.</returns>
    public double Add(ResourceAmount item)
    {
        var added = Math.Min(item.Amount, Room(item.Resource));
        _amounts[item.Resource] = Get(item.Resource) + added;
        return added;
    }

    /// <summary>Takes everything or nothing.</summary>
    public bool TryTake(IReadOnlyList<ResourceAmount> items)
    {
        if (items.Any(i => Get(i.Resource) < i.Amount))
        {
            return false;
        }

        foreach (var item in items)
        {
            _amounts[item.Resource] = Get(item.Resource) - item.Amount;
        }

        return true;
    }
}
