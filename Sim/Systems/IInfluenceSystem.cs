using Kvartal.Sim.Model;

namespace Kvartal.Sim.Systems;

/// <summary>What communities remember about players, and what that adds up to.</summary>
public interface IInfluenceSystem
{
    /// <summary>Any deed, good or bad: points may be negative.</summary>
    void Remember(Community community, PlayerId by, DeedKind kind, double points);

    /// <summary>Someone brought something to a site; it counts if a community takes its supplies there.</summary>
    void Delivered(SiteId site, PlayerId? by, ResourceId resource, double amount);

    /// <summary>Someone took something from a site; it counts if it is a community's supply point.</summary>
    void Taken(SiteId site, PlayerId? by, ResourceId resource, double amount);

    /// <returns>0 to 100.</returns>
    double Of(Community community, PlayerId player);

    /// <summary>Memory slowly fades.</summary>
    void Step(float dt);
}
