using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Domain.Cables;

namespace PcShop.Core.Cables;

/// <summary>A connector and how far it is from the point the player clicked, in metres.</summary>
/// <param name="Connector">The connector.</param>
/// <param name="Distance">How far the connector's point is from the click: from the line of the click's ray (<see cref="ConnectorPick.FromRay"/>).</param>
public sealed record ConnectorCandidate(Connector Connector, float Distance);

/// <summary>
/// Which connector a drop meant (change 0038, R3). The supply's outlets stand a few millimetres apart, so the click rarely lands on one exactly: of the connectors within reach, the
/// plug's own kind and free is preferred, then its own kind, then the nearest of any kind (which refuses, naming why). A connector is judged by how near the click's ray passes it, not by
/// the surface the ray meets first: a lead or a plug in front of it, or the far end of its block, still means it (Kieron's playthrough of M3, 21 Dec 2026).
/// </summary>
public static class ConnectorPick
{
    /// <summary>
    /// How far from a connector's point a click still means that connector, in metres: anywhere on the board's power blocks, the longest connectors a plug goes in (40 mm, so 20 mm from
    /// the point in the middle of the block), with 2 mm to spare.
    /// </summary>
    public const float Reach = 0.022f;

    /// <summary>True when a plug of <paramref name="plugKind"/> goes in <paramref name="connector"/>: its own kind, and free. The pick prefers these; the connectors shown lit while a plug is held.</summary>
    public static bool Fits(string plugKind, Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        return connector.Kind == plugKind && connector.Held is null;
    }

    /// <summary>The connector a plug of <paramref name="plugKind"/> dropped at the click means; null when none is within <see cref="Reach"/>.</summary>
    public static Connector? Choose(string plugKind, IEnumerable<ConnectorCandidate> candidates)
    {
        ArgumentException.ThrowIfNullOrEmpty(plugKind);
        ArgumentNullException.ThrowIfNull(candidates);
        var near = candidates.Where(candidate => candidate.Distance <= Reach).OrderBy(candidate => candidate.Distance).ToList();
        return (near.FirstOrDefault(candidate => Fits(plugKind, candidate.Connector))
            ?? near.FirstOrDefault(candidate => candidate.Connector.Kind == plugKind)
            ?? near.FirstOrDefault())?.Connector;
    }

    /// <summary>
    /// How far <paramref name="point"/> is from the ray that starts at <paramref name="origin"/> and runs along <paramref name="direction"/>: from the nearest point of the ray, which is the
    /// origin for a point behind it.
    /// </summary>
    public static float FromRay(Vector3 point, Vector3 origin, Vector3 direction) => FromRay(point, origin, direction, null);

    /// <summary>
    /// As the three-argument form, but a point deeper along the ray than <paramref name="surface"/> (the distance from the origin to the first part the ray meets, cables aside) by more than
    /// <see cref="Reach"/> is behind what the click met and is no connector it meant: infinite. Null for a ray that meets nothing: no limit.
    /// </summary>
    public static float FromRay(Vector3 point, Vector3 origin, Vector3 direction, float? surface)
    {
        var along = direction.Normalized();
        var offset = point - origin;
        var ahead = Math.Max(0f, offset.Dot(along));
        return surface is { } met && ahead > met + Reach ? float.PositiveInfinity : offset.DistanceTo(along * ahead);
    }
}
