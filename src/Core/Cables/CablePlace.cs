using System;
using System.Collections.Generic;
using Godot;
using PcShop.Domain.Cables;

namespace PcShop.Core.Cables;

/// <summary>
/// Where a cable's plugs are (change 0038): a plugged plug is at its connector's point, and a loose one hangs a little way out of the connector it belongs to. From those places a
/// cable's runs follow, so the same function serves the drawing and the tests. The connector's place is the game's to give: <paramref name="pointOf"/> says it, as a point and the way
/// the plug points out of its part.
/// </summary>
public static class CablePlace
{
    /// <summary>How far out of its connector a loose plug hangs, in metres: clear of the part, so it can be seen and clicked.</summary>
    public const float LooseLift = 0.03f;

    /// <summary>Where <paramref name="plug"/> is and which way it points; null for a plug that has never been near a connector.</summary>
    public static (Vector3 Point, Vector3 Normal)? Of(Plug plug, Func<Connector, (Vector3 Point, Vector3 Normal)> pointOf)
    {
        ArgumentNullException.ThrowIfNull(plug);
        ArgumentNullException.ThrowIfNull(pointOf);
        if (plug.In is { } connector)
        {
            return pointOf(connector);
        }

        if (plug.Home is not { } home)
        {
            return null;
        }

        var (point, normal) = pointOf(home);
        return (point + (normal * LooseLift), normal);
    }

    /// <summary>The job of laying <paramref name="cable"/> as its plugs are now: a run between each two plugs along it; null when a plug has no place.</summary>
    public static CableJob? JobFor(Cable cable, float radius, Func<Connector, (Vector3 Point, Vector3 Normal)> pointOf)
    {
        ArgumentNullException.ThrowIfNull(cable);
        var places = new List<(Vector3 Point, Vector3 Normal)>();
        foreach (var plug in cable.Plugs)
        {
            if (Of(plug, pointOf) is not { } place)
            {
                return null;
            }

            places.Add(place);
        }

        var legs = new List<CableLeg>();
        for (var index = 1; index < places.Count; index++)
        {
            legs.Add(new CableLeg(places[index - 1].Point, places[index - 1].Normal, places[index].Point, places[index].Normal));
        }

        return new CableJob(cable.Id, legs, radius);
    }
}
