using System;
using System.Collections.Generic;

namespace PcShop.Core;

/// <summary>The only parts the first change models (R15, AC19).</summary>
public enum MachinePart
{
    /// <summary>The bench case.</summary>
    Case,

    /// <summary>The one ISA slot.</summary>
    IsaSlot,

    /// <summary>The ISA VGA card.</summary>
    VgaCard,

    /// <summary>The power switch.</summary>
    PowerSwitch,

    /// <summary>The monitor.</summary>
    Monitor,
}

/// <summary>
/// The machine on the bench (R3): power, the ISA slot with its card, and what POST makes of it. The result depends
/// only on the slot as it is now, never on the order of play. Every action that touches the card goes through a guard
/// here that returns a <see cref="Refusal"/> and changes nothing when it refuses (R11).
/// </summary>
public sealed class Machine
{
    /// <summary>A machine whose slot holds <paramref name="fitted"/>, screwed in, with the power off; <paramref name="fanWorks"/> says whether its fan turns.</summary>
    public Machine(Card fitted, bool fanWorks = true)
    {
        FanWorks = fanWorks;
        Slot = IsaSlot.WithFitted(fitted);
        Slot.Changed += OnSlotChanged;
    }

    /// <summary>Raised after the power or the slot changes.</summary>
    public event Action? Changed;

    /// <summary>The parts of the machine, exactly the ones this change names.</summary>
    public static IReadOnlyList<MachinePart> Parts { get; } = Enum.GetValues<MachinePart>();

    /// <summary>The ISA slot.</summary>
    public IsaSlot Slot { get; }

    /// <summary>True while the power is on.</summary>
    public bool IsPoweredOn { get; private set; }

    /// <summary>True when the machine's fan turns. Always true in the shop's machine for now; nothing breaks it yet.</summary>
    public bool FanWorks { get; }

    /// <summary>True while the monitor has a picture: set to POST's result at power-on, and cleared at power-off. Changes to the card while it runs leave it as it was.</summary>
    public bool HasPicture { get; private set; }

    /// <summary>True once the machine has powered on and booted with the slot as it is now; any change to the card or its screw clears it (R10).</summary>
    public bool BootedSinceChange { get; private set; }

    /// <summary>What POST makes of the machine as it is now: it boots only with a working VGA card fitted (screwed in); otherwise the video fault.</summary>
    public PostResult Post() =>
        Slot is { State: SlotState.Fitted, Card: { Kind: CardKind.Vga, IsWorking: true } }
            ? new PostResult(true, BeepKind.GoodBoot)
            : new PostResult(false, BeepKind.VideoFault);

    /// <summary>Switches on (cover on or off, R4) and returns POST's result; a boot sets <see cref="BootedSinceChange"/>. Already on: the result again, nothing else changes.</summary>
    public PostResult PowerOn()
    {
        var result = Post();
        if (IsPoweredOn)
        {
            return result;
        }

        IsPoweredOn = true;
        HasPicture = result.Boots;
        BootedSinceChange = result.Boots;
        Changed?.Invoke();
        return result;
    }

    /// <summary>What a click on the power switch does: switches on and returns POST's result, or switches off and returns null.</summary>
    public PostResult? TogglePower()
    {
        if (IsPoweredOn)
        {
            PowerOff();
            return null;
        }

        return PowerOn();
    }

    /// <summary>
    /// What a press on the power switch with <paramref name="tool"/> in hand does: the same as <see cref="TogglePower"/> when the tool works on the switch
    /// (every tool does), else nothing, and null.
    /// </summary>
    public PostResult? PressSwitch(Tool tool) => ToolUse.Acts(tool, ThingKind.PowerSwitch) ? TogglePower() : null;

    /// <summary>Switches off. Whether it booted since the last change is kept.</summary>
    public void PowerOff()
    {
        if (!IsPoweredOn)
        {
            return;
        }

        IsPoweredOn = false;
        HasPicture = false;
        Changed?.Invoke();
    }

    /// <summary>How many bracket screws the machine has: one, for its one ISA slot.</summary>
    public const int BracketScrews = 1;

    /// <summary>Whether the card and its bracket can be reached: only with the cover off. The screwdriver asks this before it touches the bracket.</summary>
    public static Refusal? Reach(bool coverOff) => coverOff ? null : Refusal.CoverMustBeOff;

    /// <summary>Undoes the bracket screw (the screw goes to the tray). Needs the cover off (<paramref name="coverOff"/>) and a card in the slot.</summary>
    public Refusal? TryUnscrew(bool coverOff) => Reach(coverOff) ?? Slot.TryUnscrew();

    /// <summary>Does the bracket screw up. Needs the cover off and a card in the slot.</summary>
    public Refusal? TryScrew(bool coverOff) => Reach(coverOff) ?? Slot.TryScrew();

    /// <summary>
    /// Pulls the card out. Refuses, nothing changing, with the cover on, with the power on, with the slot empty, or with the screw still in,
    /// checked in that order; <paramref name="card"/> is the card on success, else null.
    /// </summary>
    public Refusal? TryPull(bool coverOff, out Card? card)
    {
        card = null;
        if (!coverOff)
        {
            return Refusal.CoverMustBeOff;
        }

        return IsPoweredOn ? Refusal.PowerMustBeOff : Slot.TryRemove(out card);
    }

    /// <summary>Seats a card in the slot (still to be screwed). Refuses with the cover on, with the power on, or with the slot taken, checked in that order.</summary>
    public Refusal? TryFit(Card card, bool coverOff)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (!coverOff)
        {
            return Refusal.CoverMustBeOff;
        }

        return IsPoweredOn ? Refusal.PowerMustBeOff : Slot.TrySeat(card);
    }

    private void OnSlotChanged()
    {
        BootedSinceChange = false;
        Changed?.Invoke();
    }
}
