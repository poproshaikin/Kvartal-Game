namespace Kvartal.Sim.Streets;

/// <summary>Labels every connected piece of the graph once, then answers instantly.</summary>
public sealed class StreetConnectivity : IStreetConnectivity
{
    private readonly int[] _component;

    public StreetConnectivity(StreetGraph graph)
    {
        // 0 means not labelled yet.
        _component = new int[graph.Nodes.Length];
        var pending = new Stack<int>();
        var count = 0;

        for (var start = 0; start < _component.Length; start++)
        {
            if (_component[start] != 0)
            {
                continue;
            }

            _component[start] = ++count;
            pending.Push(start);

            while (pending.TryPop(out var node))
            {
                foreach (var edge in graph.Nodes[node].Edges)
                {
                    if (_component[edge.To] == 0)
                    {
                        _component[edge.To] = count;
                        pending.Push(edge.To);
                    }
                }
            }
        }
    }

    public bool AreConnected(int a, int b) => _component[a] == _component[b];
}
