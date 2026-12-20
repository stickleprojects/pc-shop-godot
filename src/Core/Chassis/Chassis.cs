using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Boot;
using PcShop.Core.Parts;
using PcShop.Domain.Boot;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Core.Chassis;

/// <summary>
/// The chassis (change 0032): the one record of the cover and of every screw. The cover's screws and the bracket screws are the same
/// <see cref="ScrewState"/> objects the screwdriver turns, so what is seen and what the rules judge cannot differ. It holds the on-switch and the power supply too:
/// pulling the mains switches it off, and in a machine that came with its cable in, the last screw going in puts a pulled cable back. The drives and the
/// motherboard are its too: the board takes its power from the chassis and starts from its first hard disk. None of them has to be there (Kieron, 21 Dec 2026): a
/// chassis with no power supply has no power, with no motherboard it has no connectors, no POST and no picture, and with no disk it starts from nothing.
/// </summary>
public sealed class Chassis : IChassis
{
    private readonly ScrewState[] _coverScrews;
    private readonly Dictionary<string, ScrewState> _bracketScrews = new(StringComparer.Ordinal);
    private readonly double _holdSeconds;
    private readonly bool _cameWithMains;

    /// <summary>
    /// A chassis with its cover on, sliding <paramref name="coverTravel"/> metres to come off, held by <paramref name="coverScrews"/> screws (0 or more), all in;
    /// every screw takes <paramref name="holdSeconds"/> of holding to undo. It holds <paramref name="powerSupply"/>, switched off, the <paramref name="motherboard"/>, the
    /// <paramref name="hardDisks"/> (the machine starts from the first) and the <paramref name="floppyDrives"/>; each may be null or empty, and a chassis may hold none of them.
    /// </summary>
    public Chassis(double coverTravel, int coverScrews, double holdSeconds, PowerSupply? powerSupply, Motherboard? motherboard, IReadOnlyList<HardDisk>? hardDisks, IReadOnlyList<FloppyDrive>? floppyDrives = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(coverScrews);
        PowerSupply = powerSupply;
        Motherboard = motherboard;
        HardDisks = hardDisks ?? [];
        FloppyDrives = floppyDrives ?? [];
        motherboard?.FitIn(this);
        _cameWithMains = powerSupply?.IsPluggedIn ?? false;
        if (powerSupply is not null)
        {
            powerSupply.Changed += OnMainsChanged;
        }

        Cover = new CoverState(coverTravel);
        _holdSeconds = holdSeconds;
        _coverScrews = Enumerable.Range(0, coverScrews).Select(_ => NewScrew()).ToArray();
    }

    /// <summary>Raised after the switch or the mains changes.</summary>
    public event Action? PowerChanged;

    /// <summary>The power supply, with its mains inlet; null for a chassis that has none.</summary>
    public PowerSupply? PowerSupply { get; }

    IPowerSupply? IChassis.PowerSupply => PowerSupply;

    /// <summary>The motherboard, with its sockets, its ISA connectors and POST; null for a chassis that has none.</summary>
    public Motherboard? Motherboard { get; }

    IMotherboard? IChassis.Motherboard => Motherboard;

    /// <summary>The hard disks, in the order the machine looks for one to start from; none for a chassis that has none.</summary>
    public IReadOnlyList<HardDisk> HardDisks { get; }

    /// <summary>The floppy drives, in the order of the job's tree; none for a chassis that has none.</summary>
    public IReadOnlyList<FloppyDrive> FloppyDrives { get; }

    /// <inheritdoc/>
    public bool IsSwitchedOn { get; private set; }

    /// <inheritdoc/>
    public bool HasPower => IsSwitchedOn && (PowerSupply?.HasPower ?? false);

    /// <summary>Where the cover is.</summary>
    public CoverState Cover { get; }

    /// <summary>The cover's screws, in the order of the model's screw points.</summary>
    public IReadOnlyList<ScrewState> CoverScrews => _coverScrews;

    /// <summary>Every screw of the chassis: the cover's, then the bracket screws.</summary>
    public IReadOnlyList<ScrewState> Screws => [.. _coverScrews, .. _bracketScrews.Values];

    /// <inheritdoc/>
    public bool CoverLocked => CoverScrewsIn > 0;

    /// <inheritdoc/>
    public bool CoverClosed => Cover.IsClosed;

    /// <inheritdoc/>
    public int CoverScrewsIn => _coverScrews.Count(screw => !screw.IsOut);

    /// <inheritdoc/>
    public int CoverScrewCount => _coverScrews.Length;

    /// <inheritdoc/>
    public bool AllScrewsIn => Screws.All(screw => !screw.IsOut);

    /// <summary>Gives the chassis the bracket screw, in, of the card at <paramref name="connector"/>; a connector has one.</summary>
    public ScrewState AddBracketScrew(string connector)
    {
        ArgumentException.ThrowIfNullOrEmpty(connector);
        var screw = NewScrew();
        return _bracketScrews.TryAdd(connector, screw) ? screw : throw new ArgumentException($"'{connector}' already has a bracket screw", nameof(connector));
    }

    /// <summary>How many bracket screws the chassis has: one for each card the machine came with.</summary>
    public int BracketScrewCount => _bracketScrews.Count;

    /// <summary>
    /// True while every card the machine came with is in its connector and held by its bracket screw (R13): a connector with a bracket screw is a card's place, so an empty one
    /// is a card missing and a screw out is a card loose. Read from the board's connectors and the screws, no second record.
    /// </summary>
    public bool CardsHeld => _bracketScrews.All(entry => Motherboard?.CardIn(entry.Key) is not null && !entry.Value.IsOut);

    /// <summary>The bracket screw of the card at <paramref name="connector"/>.</summary>
    public ScrewState BracketScrew(string connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        return _bracketScrews.TryGetValue(connector, out var screw) ? screw : throw new ArgumentException($"'{connector}' has no bracket screw", nameof(connector));
    }

    /// <inheritdoc/>
    public Refusal? Reach() => Cover.IsOff ? null : Refusal.CoverMustBeOff;

    /// <summary>The place of the ISA connector <paramref name="connector"/> of the motherboard: where a card goes.</summary>
    public static Place IsaPlace(string connector)
    {
        ArgumentException.ThrowIfNullOrEmpty(connector);
        return new Place(Motherboard.IsaTakes, connector);
    }

    /// <summary>Where <paramref name="part"/> is fitted now, read from the board's connectors (no second record is kept, R14); null when it is fitted nowhere.</summary>
    public Place? PlaceOf(IPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (Motherboard is not { } board)
        {
            return null;
        }

        var connector = board.IsaConnectors.FirstOrDefault(point => board.CardIn(point)?.Unit == part.Unit);
        return connector is null ? null : IsaPlace(connector);
    }

    /// <summary>
    /// Takes the part out of <paramref name="place"/> (R4 to R7). Refuses, nothing changing, with the cover on, with the power on, with no motherboard, with the place empty,
    /// or with what holds the part still in (a card's bracket screw), checked in that order; <paramref name="part"/> is the part on success, else null.
    /// </summary>
    public Refusal? TakeOut(Place place, out IPart? part)
    {
        part = null;
        if (Reach() is { } outOfReach)
        {
            return outOfReach;
        }

        if (HasPower)
        {
            return Refusal.PowerMustBeOff;
        }

        if (Motherboard is not { } board)
        {
            return Refusal.NoMotherboard;
        }

        if (board.CardIn(place.Point) is not null && Secure(place.Point) is null)
        {
            return Refusal.BracketScrewIn;
        }

        var refusal = board.TryRemove(place.Point, out var card);
        part = card;
        return refusal;
    }

    /// <summary>
    /// Fits <paramref name="part"/> in <paramref name="place"/> (still to be screwed). Refuses, nothing changing, with the cover on, with the power on, with a slot of another kind
    /// than the part fits (the rule is <see cref="SlotFit"/>), with no motherboard, or with the place taken, checked in that order.
    /// </summary>
    public Refusal? Fit(Place place, IPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (Reach() is { } outOfReach)
        {
            return outOfReach;
        }

        if (HasPower)
        {
            return Refusal.PowerMustBeOff;
        }

        if (SlotFit.Refusal(place.Takes, part.ModelId, part.Fits) is not null || part is not IIsaCard card)
        {
            return Refusal.WrongKind;
        }

        return Motherboard is { } board ? board.TrySeat(place.Point, card) : Refusal.NoMotherboard;
    }

    /// <inheritdoc/>
    public Refusal? Secure(string connector) => BracketScrew(connector).IsOut ? Refusal.NotScrewedIn : null;

    /// <inheritdoc/>
    public void SwitchOn()
    {
        if (!IsSwitchedOn && (PowerSupply?.HasPower ?? false))
        {
            IsSwitchedOn = true;
            RaisePowerChanged();
        }
    }

    /// <inheritdoc/>
    public void SwitchOff()
    {
        if (IsSwitchedOn)
        {
            IsSwitchedOn = false;
            RaisePowerChanged();
        }
    }

    /// <summary>Works the on-switch: off when it is on, else on.</summary>
    public void ToggleSwitch()
    {
        if (IsSwitchedOn)
        {
            SwitchOff();
        }
        else
        {
            SwitchOn();
        }
    }

    /// <summary>What a press on the switch with <paramref name="tool"/> in hand does: <see cref="ToggleSwitch"/> when the tool works on it (every tool does), else nothing.</summary>
    public void PressSwitch(Tool tool)
    {
        if (ToolUse.Acts(tool, ThingKind.PowerSwitch))
        {
            ToggleSwitch();
        }
    }

    /// <summary>What a click on the mains cable with <paramref name="tool"/> in hand does: with a tool that works on it (the hand), pulls it out when it is in, else plugs it in.</summary>
    public void PressCable(Tool tool)
    {
        if (!ToolUse.Acts(tool, ThingKind.MainsCable))
        {
            return;
        }

        if (PowerSupply is null)
        {
            return;
        }

        if (PowerSupply.IsPluggedIn)
        {
            PowerSupply.Unplug();
        }
        else
        {
            PowerSupply.PlugIn();
        }
    }

    // However the cable is pulled, the switch goes off with it, so that putting it back starts nothing until the switch is pressed (issue #207).
    private void OnMainsChanged()
    {
        if (PowerSupply is { IsPluggedIn: false })
        {
            IsSwitchedOn = false;
        }

        RaisePowerChanged();
    }

    // The board hears first, so that whoever listens to the chassis finds the board already in step.
    private void RaisePowerChanged()
    {
        Motherboard?.OnPowerChanged();
        PowerChanged?.Invoke();
    }

    private ScrewState NewScrew()
    {
        var screw = new ScrewState(_holdSeconds);
        screw.Refitted += OnScrewRefitted;
        return screw;
    }

    private void OnScrewRefitted()
    {
        if (_cameWithMains && AllScrewsIn)
        {
            PowerSupply?.PlugIn();
        }
    }

    /// <summary>Drags the cover <paramref name="metres"/> along its rails (positive is back, off the chassis); it does not move while locked.</summary>
    public CoverDragOutcome DragCover(double metres) => Cover.Drag(metres, CoverLocked);
}
