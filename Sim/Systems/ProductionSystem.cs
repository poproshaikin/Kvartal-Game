using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

public sealed class ProductionSystem(World world) : IProductionSystem
{
    public void Step(float dt)
    {
        foreach (var site in world.Sites.Values)
        {
            if (site.Production is { } production)
            {
                Work(site, production, dt);
            }
        }
    }

    private void Work(Site site, Production production, double left)
    {
        // Leftover time carries over to the next batch.
        while (left > 0)
        {
            if (site.BatchElapsed is null)
            {
                // Inputs are taken when a batch starts.
                if (!site.Stock.TryTake(production.Inputs))
                {
                    return;
                }

                site.BatchElapsed = 0;
            }

            var spent = Math.Min(left, production.Seconds - site.BatchElapsed.Value);
            site.BatchElapsed += spent;
            left -= spent;

            if (site.BatchElapsed >= production.Seconds)
            {
                foreach (var output in production.Outputs)
                {
                    site.Stock.Add(output);
                }

                site.BatchElapsed = null;
            }
        }
    }
}
