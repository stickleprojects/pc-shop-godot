using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>How far straight out of its connector a loose plug comes before it hangs another way, in metres: off the part's face.</summary>
    public const float LooseStandOff = 0.01f;

    // How far off a whole axis a way may be and still be that axis (or its opposite): a connector that points along an axis has no other way along it.
    private const float AlongAxis = 0.95f;

    // The ways a loose plug may hang when straight out of its connector has no room: along each axis, the one nearest the way to the cable's other ends tried first.
    private static readonly Vector3[] OtherWays = [Vector3.Up, Vector3.Down, Vector3.Left, Vector3.Right, Vector3.Back, Vector3.Forward];

    /// <summary>
    /// Where <paramref name="plug"/> is and which way it points; null for a plug that has never been near a connector. A loose plug hangs <see cref="LooseLift"/> straight out of its
    /// connector; given the <paramref name="room"/>, it hangs there only when it and the start of its lead (<see cref="GridRouter.PlugExitLength"/> on) are clear of the parts, and else the
    /// first other way that is (<see cref="LooseStandOff"/> out, then <see cref="LooseLift"/> along an axis, the axis nearest the way to the cable's other ends first, as a lead falls), so that it never
    /// hangs inside a part (Kieron's playthrough of M3, 21 Dec 2026).
    /// </summary>
    /// <remarks>A loose plug the player put down somewhere (<paramref name="dropped"/> gives where) lies there instead, its lead rising: the cable is laid from its plugged end to it.</remarks>
    public static (Vector3 Point, Vector3 Normal)? Of(Plug plug, Func<Connector, (Vector3 Point, Vector3 Normal)> pointOf, CableRoom? room = null, Func<Plug, Vector3?>? dropped = null)
    {
        ArgumentNullException.ThrowIfNull(plug);
        ArgumentNullException.ThrowIfNull(pointOf);
        if (plug.In is { } connector)
        {
            return pointOf(connector);
        }

        if (dropped?.Invoke(plug) is { } down)
        {
            return (down, Vector3.Up);
        }

        if (plug.Home is not { } home)
        {
            return null;
        }

        var (point, normal) = pointOf(home);
        var straight = (point + (normal * LooseLift), normal);
        if (room is null || HasRoom(room, straight, point))
        {
            return straight;
        }

        var off = point + (normal * LooseStandOff);
        var others = plug.Cable.Plugs.Where(other => other != plug && (other.In ?? other.Home) is not null).Select(other => pointOf((other.In ?? other.Home)!).Point).ToList();
        var toOthers = others.Count == 0 ? Vector3.Zero : (others.Aggregate(Vector3.Zero, (sum, other) => sum + other) / others.Count) - point;
        foreach (var way in OtherWays.Where(way => Math.Abs(way.Dot(normal)) < AlongAxis).OrderByDescending(way => way.Dot(toOthers)))
        {
            var place = (off + (way * LooseLift), way);
            if (HasRoom(room, place, point))
            {
                return place;
            }
        }

        return straight;
    }

    // A loose plug has room where it hangs, and its lead's first cell is outside every part.
    private static bool HasRoom(CableRoom room, (Vector3 Point, Vector3 Normal) place, Vector3 home) =>
        room.IsClear(place.Point, home) && room.IsClear(place.Point + (place.Normal * GridRouter.PlugExitLength), home, touching: true);

    /// <summary>The job of laying <paramref name="cable"/> as its plugs are now (a loose one where <see cref="Of"/> hangs it in <paramref name="room"/>): a run between each two plugs along it; null when a plug has no place.</summary>
    public static CableJob? JobFor(Cable cable, float radius, Func<Connector, (Vector3 Point, Vector3 Normal)> pointOf, CableRoom? room = null, Func<Plug, Vector3?>? dropped = null)
    {
        ArgumentNullException.ThrowIfNull(cable);
        var places = new List<(Vector3 Point, Vector3 Normal)>();
        foreach (var plug in cable.Plugs)
        {
            if (Of(plug, pointOf, room, dropped) is not { } place)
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
