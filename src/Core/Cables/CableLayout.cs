using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Domain.Cables;

namespace PcShop.Core.Cables;

/// <summary>
/// What the machine's cables are laid from (change 0038, R8; Kieron, 22 Dec 2026: the layout is stable and never random). Every cable has a place in the layout where it belongs, plugged in or
/// not, in the machine's fixed order, so removing or connecting one changes no other, and history does not matter: the layout follows from the parts alone. Only the cables that are plugged in are
/// drawn. A cable with a plug that belongs on a part that is not fitted has no place (it cannot be connected) until the part is back.
/// </summary>
public static class CableLayout
{
    /// <summary>The jobs of laying the cables of <paramref name="cables"/> that belong on the parts fitted (<paramref name="owners"/>), in their order.</summary>
    public static IReadOnlyList<CableJob> Jobs(IReadOnlyList<Cable> cables, IReadOnlyList<IConnectorOwner> owners, Func<Cable, CableType> typeOf, Func<Connector, (Vector3 Point, Vector3 Normal)> pointOf)
    {
        ArgumentNullException.ThrowIfNull(cables);
        ArgumentNullException.ThrowIfNull(owners);
        ArgumentNullException.ThrowIfNull(typeOf);
        ArgumentNullException.ThrowIfNull(pointOf);
        var fitted = owners.SelectMany(owner => owner.Connectors).ToHashSet();
        return [.. cables.Where(cable => cable.Plugs.All(plug => plug.Home is { } home && fitted.Contains(home))).Select(cable => CablePlace.JobFor(cable, typeOf(cable).ClearanceRadius, pointOf, typeOf(cable).ExitLength)!)];
    }
}
