using System;
using System.Collections.Generic;
using System.Linq;

namespace PcShop.Domain.Cables;

/// <summary>
/// A connector on a part (change 0038): it holds one plug or none, and the part that owns it answers whether it is plugged in. That is the one record of what is plugged
/// where: the cable only says which connectors its plugs go in (<see cref="Plug.In"/>), and is never asked.
/// </summary>
public sealed class Connector
{
    /// <summary>A connector of the part called <paramref name="id"/>, taking plugs of <paramref name="kind"/>; <paramref name="isSource"/> when it feeds a cable (the supply's outlet, the controller card's header), and not when it takes what the cable carries.</summary>
    /// <param name="id">Its name on the part (<c>p8</c>).</param>
    /// <param name="kind">What plugs fit it (<c>p8</c>, <c>drive-power</c>): a plug goes in only a connector of its own kind.</param>
    /// <param name="isSource">True for the end that feeds the cable.</param>
    /// <param name="rails">The power rails the connector carries into its part (<c>+5V</c>); none for a connector that carries no power.</param>
    public Connector(string id, string kind, bool isSource, IReadOnlyList<string>? rails = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(kind);
        Id = id;
        Kind = kind;
        IsSource = isSource;
        Rails = rails ?? [];
    }

    /// <summary>Its name on the part.</summary>
    public string Id { get; }

    /// <summary>What plugs fit it.</summary>
    public string Kind { get; }

    /// <summary>True when it feeds the cable that is plugged in it.</summary>
    public bool IsSource { get; }

    /// <summary>The power rails it carries into its part.</summary>
    public IReadOnlyList<string> Rails { get; }

    /// <summary>True while the machine has a cable for this connector: with none (the game at a high hint level) nothing has to be plugged in.</summary>
    public bool IsNeeded { get; private set; }

    /// <summary>The plug in the connector, or null when it is empty.</summary>
    public Plug? Held { get; internal set; }

    /// <summary>True while a plug is in the connector.</summary>
    public bool IsPluggedIn => Held is not null;

    /// <summary>
    /// True when the connector does what it is for: it is not needed, or a plug is in it and, for a connector that takes what a cable carries, the cable's source end is
    /// in its connector too. A cable plugged at one end only gives nothing.
    /// </summary>
    public bool IsLive => !IsNeeded || (Held is { } plug && (IsSource || plug.Cable.SourcePlug.IsPluggedIn));

    /// <summary>Says the machine has a cable for this connector, so that it has to hold a plug to be live.</summary>
    public void Need() => IsNeeded = true;

    /// <summary>The power rails the live ones of <paramref name="connectors"/> carry: the rails the part that owns them is fed with.</summary>
    public static IReadOnlyList<string> LiveRails(IEnumerable<Connector> connectors)
    {
        ArgumentNullException.ThrowIfNull(connectors);
        return [.. connectors.Where(connector => connector.IsLive).SelectMany(connector => connector.Rails).Distinct()];
    }
}
