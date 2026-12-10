namespace Kvartal.Sim.Model;

/// <summary>How much of each resource lies somewhere.</summary>
public sealed class Stock
{
    private readonly Dictionary<ResourceId, double> _amounts = new();

    public IReadOnlyDictionary<ResourceId, double> Amounts => _amounts;

    public double Get(ResourceId id) => _amounts.GetValueOrDefault(id);

    public void Add(ResourceAmount item) => _amounts[item.Resource] = Get(item.Resource) + item.Amount;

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
