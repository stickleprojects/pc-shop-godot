using System;
using PcShop.Domain.Chassis;

namespace PcShop.Domain.Cables;

/// <summary>One end of a cable, or a plug partway along it: it is in a connector or loose, and goes only in a connector of its own kind.</summary>
public sealed class Plug
{
    internal Plug(Cable cable, int index, string kind, bool isFixed = false)
    {
        IsFixed = isFixed;
        Cable = cable;
        Index = index;
        Kind = kind;
    }

    /// <summary>The cable the plug is on.</summary>
    public Cable Cable { get; }

    /// <summary>Where the plug is on its cable: 0 is the source end, then the plugs in order along the cable.</summary>
    public int Index { get; }

    /// <summary>True for a plug fixed to the part its cable comes from (a power lead at the supply): it is plugged in from the start and never comes out.</summary>
    public bool IsFixed { get; }

    /// <summary>The kind of connector the plug fits.</summary>
    public string Kind { get; }

    /// <summary>The connector the plug is in, or null when it is loose. Set only through <see cref="TryPlugIn"/> and <see cref="Unplug"/>.</summary>
    public Connector? In { get; private set; }

    /// <summary>True while the plug is in a connector.</summary>
    public bool IsPluggedIn => In is not null;

    /// <summary>The connector the plug was last in, or was wired to when the machine was built: where a loose plug is shown, hanging by it. Null until it has been in one.</summary>
    public Connector? Home { get; private set; }

    /// <summary>Says where the plug belongs when it is loose (<see cref="Home"/>), without putting it in: the machine builds a cable that arrives loose this way.</summary>
    public void WireTo(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        Home = connector;
    }

    /// <summary>Puts the loose plug in <paramref name="connector"/>. Refuses, nothing changing, with <see cref="Refusal.WrongKind"/> when the connector is of another kind, <see cref="Refusal.WrongEnd"/> when a far end meets an outlet, and <see cref="Refusal.ConnectorTaken"/> when it holds a plug.</summary>
    /// <exception cref="InvalidOperationException">The plug is in a connector already: it has to be unplugged first.</exception>
    public Refusal? TryPlugIn(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        if (In is not null)
        {
            throw new InvalidOperationException("the plug is in a connector: unplug it first");
        }

        if (connector.Kind != Kind)
        {
            return Refusal.WrongKind;
        }

        if (connector.IsSource && Cable.SourcePlug != this)
        {
            return Refusal.WrongEnd;
        }

        if (connector.Held is not null)
        {
            return Refusal.ConnectorTaken;
        }

        connector.Held = this;
        In = connector;
        Home = connector;
        return null;
    }

    /// <summary>Pulls the plug out of its connector. Already loose: nothing changes.</summary>
    public void Unplug()
    {
        if (IsFixed)
        {
            throw new InvalidOperationException("the plug is fixed and does not come out");
        }

        if (In is { } connector)
        {
            connector.Held = null;
            In = null;
        }
    }
}
