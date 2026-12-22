using System;
using System.Collections.Generic;
using Godot;
using PcShop.Domain.Cables;

namespace PcShop.Core.Cables;

/// <summary>
/// Where a cable's plugs are (change 0038): a plugged plug is at its connector's point, with the way it points out of its part. A cable that is removed is not drawn (Kieron, 21 Dec 2026: a cable is
/// connected or removed, never held or loose), but it keeps its place in the layout. A cable's runs follow from where it belongs, so the same function serves the drawing and the tests. The connector's place is the game's to give:
/// <paramref name="pointOf"/> says it, as a point and the way the plug points out of its part.
/// </summary>
public static class CablePlace
{
    /// <summary>Where <paramref name="plug"/> is and which way it points; null for a plug that is out.</summary>
    public static (Vector3 Point, Vector3 Normal)? Of(Plug plug, Func<Connector, (Vector3 Point, Vector3 Normal)> pointOf)
    {
        ArgumentNullException.ThrowIfNull(plug);
        ArgumentNullException.ThrowIfNull(pointOf);
        return plug.In is { } connector ? pointOf(connector) : null;
    }

    /// <summary>
    /// The job of laying <paramref name="cable"/> where it belongs (<see cref="Plug.Home"/>), plugged in or removed (<see cref="CableLayout"/>): a run between each two plugs along it; null when a plug
    /// belongs nowhere (the machine is not wired).
    /// </summary>
    public static CableJob? JobFor(Cable cable, float radius, Func<Connector, (Vector3 Point, Vector3 Normal)> pointOf, float exitLength = GridRouter.PlugExitLength)
    {
        ArgumentNullException.ThrowIfNull(cable);
        ArgumentNullException.ThrowIfNull(pointOf);
        var places = new List<(Vector3 Point, Vector3 Normal)>();
        foreach (var plug in cable.Plugs)
        {
            if (plug.Home is not { } home)
            {
                return null;
            }

            places.Add(pointOf(home));
        }

        var legs = new List<CableLeg>();
        for (var index = 1; index < places.Count; index++)
        {
            legs.Add(new CableLeg(places[index - 1].Point, places[index - 1].Normal, places[index].Point, places[index].Normal));
        }

        return new CableJob(cable.Id, legs, radius, exitLength);
    }
}
