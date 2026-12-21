using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Domain.Cables;

namespace PcShop.Core.Cables;

/// <summary>A connector and how far it is from the point the player clicked, in metres.</summary>
/// <param name="Connector">The connector.</param>
/// <param name="Distance">The distance from the click's point on the part to the connector's point.</param>
public sealed record ConnectorCandidate(Connector Connector, float Distance);

/// <summary>
/// Which connector a drop meant (change 0038, R3). The supply's outlets stand a few millimetres apart, so the click rarely lands on one exactly: of the connectors within reach, the
/// plug's own kind and free is preferred, then its own kind, then the nearest of any kind (which refuses, naming why).
/// </summary>
public static class ConnectorPick
{
    /// <summary>How far from a connector's point a click still means that connector, in metres: a little beyond the plug's own size.</summary>
    public const float Reach = 0.012f;

    /// <summary>The connector a plug of <paramref name="plugKind"/> dropped at the click means; null when none is within <see cref="Reach"/>.</summary>
    public static Connector? Choose(string plugKind, IEnumerable<ConnectorCandidate> candidates)
    {
        ArgumentException.ThrowIfNullOrEmpty(plugKind);
        ArgumentNullException.ThrowIfNull(candidates);
        var near = candidates.Where(candidate => candidate.Distance <= Reach).OrderBy(candidate => candidate.Distance).ToList();
        return (near.FirstOrDefault(candidate => candidate.Connector.Kind == plugKind && candidate.Connector.Held is null)
            ?? near.FirstOrDefault(candidate => candidate.Connector.Kind == plugKind)
            ?? near.FirstOrDefault())?.Connector;
    }
}
