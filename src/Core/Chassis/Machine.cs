using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Bios;
using PcShop.Core.Boot;
using PcShop.Core.Cables;
using PcShop.Core.Parts;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Core.Chassis;

/// <summary>The parts the machine models.</summary>
public enum MachinePart
{
    /// <summary>The bench case.</summary>
    Case,

    /// <summary>The one ISA slot.</summary>
    IsaSlot,

    /// <summary>The ISA VGA card.</summary>
    VgaCard,

    /// <summary>The power supply with its fan.</summary>
    PowerSupply,

    /// <summary>The hard disk.</summary>
    HardDisk,

    /// <summary>The power switch.</summary>
    PowerSwitch,

    /// <summary>The monitor.</summary>
    Monitor,
}

/// <summary>
/// The machine on the bench (R3): the facade the game calls. The chassis owns the cover, the screws, the switch, the power supply, the drives and the motherboard
/// (change 0032), and the motherboard owns the ISA connectors, POST and the start-up delay. The machine keeps no state that they hold: it forwards the board's results and its
/// <see cref="Checked"/> event, and puts the guards of the chassis in front of the card operations. Every action that touches a card goes through such a guard, which
/// returns a <see cref="Refusal"/> and changes nothing when it refuses (R11).
/// </summary>
public sealed class Machine
{
    /// <summary>The machine in <paramref name="chassis"/>, which has the motherboard, the power supply and the drives.</summary>
    public Machine(Chassis chassis)
    {
        ArgumentNullException.ThrowIfNull(chassis);
        Chassis = chassis;
        chassis.PartsChanged += OnPartsChanged;
        Listen(chassis.Motherboard);
    }

    private Motherboard? _listeningTo;

    /// <summary>Raised after the power or a card changes, and when the power-on checks give their result.</summary>
    public event Action? Changed;

    /// <summary>Raised once per switch-on, when the start-up delay is over and the power-on checks have run, with their result.</summary>
    public event Action<PostResult>? Checked;

    /// <summary>The parts of the machine, exactly the ones this change names.</summary>
    public static IReadOnlyList<MachinePart> Parts { get; } = Enum.GetValues<MachinePart>();

    /// <summary>The chassis, with the cover and every screw, the power supply, the drives and the motherboard.</summary>
    public Chassis Chassis { get; }

    /// <summary>The card on the board's <paramref name="connector"/>, or null when it is empty or the chassis has no board. A connector the board does not have is a programming error.</summary>
    public IIsaCard? CardIn(string connector) => Chassis.Motherboard?.CardIn(connector);

    /// <summary>True while the machine has power: the chassis says so.</summary>
    public bool IsPoweredOn => Chassis.HasPower;

    /// <summary>True from switch-on until the power-on checks have run: the power is on, but there is no result yet.</summary>
    public bool IsStartingUp => Chassis.Motherboard?.IsStartingUp ?? false;

    /// <summary>The power supply with the machine's fan, which is in the chassis; null when the chassis has none.</summary>
    public PowerSupply? PowerSupply => Chassis.PowerSupply;

    /// <summary>True while the monitor has a picture: the board's result.</summary>
    public bool HasPicture => Chassis.Motherboard?.HasPicture ?? false;

    /// <summary>True once the machine has booted with its cards as they are now: the board's result (see <see cref="Motherboard.BootedSinceChange"/>).</summary>
    public bool BootedSinceChange => Chassis.Motherboard?.BootedSinceChange ?? false;

    /// <summary>True once the monitor has had a picture with the cards as they are now: the board's result (see <see cref="Motherboard.ShowedPictureSinceChange"/>).</summary>
    public bool ShowedPictureSinceChange => Chassis.Motherboard?.ShowedPictureSinceChange ?? false;

    /// <summary>Switches on at the chassis (cover on or off, R4): the machine starts up, and its checks run when <see cref="Advance"/> has counted the start-up delay. Already on, or without mains: nothing changes.</summary>
    public void PowerOn() => Chassis.SwitchOn();

    /// <summary>Lets <paramref name="seconds"/> of play time pass: the board counts the start-up delay and runs the power-on checks once when it is over (<see cref="Motherboard.Advance"/>).</summary>
    public void Advance(double seconds) => Chassis.Motherboard?.Advance(seconds);

    /// <summary>Switches off at the chassis, dropping a start-up delay that was under way. Whether it booted since the last change is kept.</summary>
    public void PowerOff() => Chassis.SwitchOff();

    /// <summary>
    /// Pulls the card off <paramref name="connector"/>: <see cref="Chassis.TakeOut"/> at that connector's place, with its refusals; <paramref name="card"/> is the card on success, else null.
    /// </summary>
    public Refusal? TryPull(string connector, out IIsaCard? card)
    {
        card = null;
        var refusal = Chassis.TakeOut(Chassis.IsaPlace(connector), out var part);
        card = part as IIsaCard;
        return refusal;
    }

    /// <summary>Seats a card on <paramref name="connector"/> (still to be screwed): <see cref="Chassis.Fit"/> at that connector's place, with its refusals.</summary>
    public Refusal? TryFit(string connector, IIsaCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return Chassis.Fit(Chassis.IsaPlace(connector), card);
    }

    // The board can be taken out and another fitted (change 0036): the machine hears whichever board is in the chassis.
    private void OnPartsChanged()
    {
        if (!ReferenceEquals(_listeningTo, Chassis.Motherboard))
        {
            Listen(Chassis.Motherboard);
        }

        Changed?.Invoke();
    }

    private void Listen(Motherboard? board)
    {
        if (_listeningTo is { } old)
        {
            old.Changed -= RaiseChanged;
            old.Checked -= RaiseChecked;
        }

        _listeningTo = board;
        if (board is not null)
        {
            board.Changed += RaiseChanged;
            board.Checked += RaiseChecked;
        }
    }

    private void RaiseChanged() => Changed?.Invoke();

    private void RaiseChecked(PostResult result) => Checked?.Invoke(result);

    /// <summary>Removes <paramref name="cable"/> whole with the Cable tool (change 0038): every plug comes out. Refused with the power on. A cable that is out already: nothing changes.</summary>
    public Refusal? TryRemoveCable(Cable cable)
    {
        ArgumentNullException.ThrowIfNull(cable);
        if (IsPoweredOn)
        {
            return Refusal.PowerMustBeOff;
        }

        Chassis.RemoveCable(cable);
        return null;
    }

    /// <summary>Connects with the Cable tool the cable that belongs to <paramref name="connector"/>, plugged in at every end. Refused with the power on, and with <see cref="Refusal.NoCableHere"/> when no cable belongs to the connector.</summary>
    public Refusal? TryConnect(Connector connector) => IsPoweredOn ? Refusal.PowerMustBeOff : Chassis.Connect(connector);
}
