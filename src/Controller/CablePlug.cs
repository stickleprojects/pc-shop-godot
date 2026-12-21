using System;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;

namespace PcShop.Controller;

/// <summary>
/// The click-one-end-then-a-connector state (change 0038, R3, R4): the player clicks a plug of a cable, then the connector it goes in. A plug that is in a connector comes out at the first
/// click and is held; a loose one is just held. The next click is where it is dropped: a connector, a part that is not one, or empty space, and the machine says whether it goes
/// (<see cref="Machine.TryPlug"/>). The drop ends the holding whatever it answers, a refusal included, so a refused plug stays loose and the player clicks it again. A cable is never
/// taken in the hand or put in the bin: nothing here reaches them.
/// </summary>
public sealed class CablePlug
{
    private readonly Machine _machine;

    /// <summary>A plug state for <paramref name="machine"/>, holding nothing.</summary>
    public CablePlug(Machine machine)
    {
        ArgumentNullException.ThrowIfNull(machine);
        _machine = machine;
    }

    /// <summary>Raised after the held plug changes.</summary>
    public event Action? HeldChanged;

    /// <summary>The loose plug the next click drops, or null.</summary>
    public Plug? Held { get; private set; }

    /// <summary>
    /// A click on <paramref name="plug"/>. With nothing held: a plug in a connector is pulled out (refused with the cover on or the power on, and then nothing is held), and the plug,
    /// out, is held. With a plug held, a click on another plug is a drop on a part that is not a connector.
    /// </summary>
    public Refusal? ClickPlug(Plug plug)
    {
        ArgumentNullException.ThrowIfNull(plug);
        if (Held is not null)
        {
            return Drop(DropTarget.Part, null);
        }

        if (plug.IsPluggedIn && _machine.TryUnplug(plug) is { } refusal)
        {
            return refusal;
        }

        if (!plug.IsPluggedIn && _machine.Chassis.Reach() is { } outOfReach)
        {
            return outOfReach;
        }

        Held = plug;
        HeldChanged?.Invoke();
        return null;
    }

    /// <summary>A click on a connector, on a part that is not one, or on empty space, while a plug is held. Nothing held: nothing happens.</summary>
    /// <param name="target">What the click landed on.</param>
    /// <param name="connector">The connector, when <paramref name="target"/> is <see cref="DropTarget.Connector"/>.</param>
    public Refusal? ClickElsewhere(DropTarget target, Connector? connector = null) => Held is null ? null : Drop(target, connector);

    /// <summary>Lets go of the held plug, where it hangs, without a drop: the plug stays loose.</summary>
    public void Cancel()
    {
        if (Held is not null)
        {
            Held = null;
            HeldChanged?.Invoke();
        }
    }

    private Refusal? Drop(DropTarget target, Connector? connector)
    {
        var plug = Held!;
        Held = null;
        HeldChanged?.Invoke();
        return _machine.TryPlug(plug, target, connector);
    }
}
