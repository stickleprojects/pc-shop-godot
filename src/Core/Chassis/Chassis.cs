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
    private readonly Dictionary<string, Fixing> _fixings = new(StringComparer.Ordinal);
    private readonly List<Bay> _bays = [];
    private readonly double _holdSeconds;
    private readonly bool _cameWithMains;

    /// <summary>
    /// A chassis with its cover on, sliding <paramref name="coverTravel"/> metres to come off, held by <paramref name="coverScrews"/> screws (0 or more), all in;
    /// every screw takes <paramref name="holdSeconds"/> of holding to undo. It holds <paramref name="powerSupply"/>, switched off, the <paramref name="motherboard"/>, the
    /// <paramref name="hardDisks"/> (the machine starts from the first) and the <paramref name="floppyDrives"/>; each may be null or empty, and a chassis may hold none of them.
    /// <paramref name="driveBays"/>, when given, are the case's drive bays with what is in each, in place of the two lists (each part of them is then in a bay of its own, without a name
    /// the job gave it); the machine then starts from the first hard disk the bays hold, a cage's disks counted at the cage's place.
    /// </summary>
    public Chassis(double coverTravel, int coverScrews, double holdSeconds, PowerSupply? powerSupply, Motherboard? motherboard, IReadOnlyList<HardDisk>? hardDisks, IReadOnlyList<FloppyDrive>? floppyDrives = null, IReadOnlyList<DriveBay>? driveBays = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(coverScrews);
        PowerSupply = powerSupply;
        Motherboard = motherboard;
        if (driveBays is not null)
        {
            foreach (var bay in driveBays)
            {
                _bays.Add(new Bay(bay.Takes, bay.Point) { Part = bay.Part });
            }
        }
        else
        {
            var number = 0;
            foreach (var drive in (IEnumerable<IPart>)[.. hardDisks ?? [], .. floppyDrives ?? []])
            {
                number++;
                _bays.Add(new Bay(drive.Fits ?? HardDisk.SmallDriveFits, $"slot.drive.{number.ToString(System.Globalization.CultureInfo.InvariantCulture)}") { Part = drive });
            }
        }

        motherboard?.FitIn(this);
        _cameWithMains = powerSupply?.IsPluggedIn ?? false;
        if (powerSupply is not null)
        {
            powerSupply.Changed += OnMainsChanged;
        }

        Cover = new CoverState(coverTravel);
        _holdSeconds = holdSeconds;
        _coverScrews = new ScrewState[coverScrews];
        for (var index = 0; index < coverScrews; index++)
        {
            _coverScrews[index] = NewScrew();
        }
    }

    /// <summary>Raised after the switch or the mains changes.</summary>
    public event Action? PowerChanged;

    /// <summary>The power supply, with its mains inlet; null for a chassis that has none.</summary>
    public PowerSupply? PowerSupply { get; }

    IPowerSupply? IChassis.PowerSupply => PowerSupply;

    /// <summary>The motherboard, with its sockets, its ISA connectors and POST; null for a chassis that has none.</summary>
    public Motherboard? Motherboard { get; }

    IMotherboard? IChassis.Motherboard => Motherboard;

    /// <summary>Raised after a drive or a cage is taken out or fitted; the cards have the board's own event.</summary>
    public event Action? PartsChanged;

    /// <summary>The hard disks fitted now (a cage's too, while the cage is fitted), in the order the machine looks for one to start from; none for a chassis that has none.</summary>
    public IReadOnlyList<HardDisk> HardDisks => [.. FittedDrives().OfType<HardDisk>()];

    /// <summary>The floppy drives fitted now, in the order of the job's tree; none for a chassis that has none.</summary>
    public IReadOnlyList<FloppyDrive> FloppyDrives => [.. FittedDrives().OfType<FloppyDrive>()];

    /// <summary>The case's drive bays, in the order of the case's data: each with what is in it, which a cage carries its drives in.</summary>
    public IReadOnlyList<string> BayPoints => [.. _bays.Select(bay => bay.Point)];

    /// <inheritdoc/>
    public bool IsSwitchedOn { get; private set; }

    /// <inheritdoc/>
    public bool HasPower => IsSwitchedOn && (PowerSupply?.HasPower ?? false);

    /// <summary>Where the cover is.</summary>
    public CoverState Cover { get; }

    /// <summary>The cover's screws, in the order of the model's screw points.</summary>
    public IReadOnlyList<ScrewState> CoverScrews => _coverScrews;

    /// <summary>Every screw of the chassis: the cover's, then the bracket screws, then those that hold a cage or a drive.</summary>
    public IReadOnlyList<ScrewState> Screws => [.. _coverScrews, .. _bracketScrews.Values, .. _fixings.Values.SelectMany(fixing => fixing.Screws)];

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

    /// <summary>
    /// True while every part the machine came with that is held by screws is in its place and has all of them in (R13): the cards by their bracket screws, the cage and each drive by theirs.
    /// A place with screws is a part's place, so an empty one is a part missing and a screw out is a part loose. Read from the board, the bays and the screws, no second record.
    /// </summary>
    public bool PartsHeld => CardsHeld && _fixings.Values.All(fixing => PartAt(fixing.Place) is not null && fixing.Screws.All(screw => !screw.IsOut));

    /// <summary>Gives the chassis the screws, in, that hold the part at <paramref name="place"/> (a cage or a drive: <paramref name="count"/>, one or more, from the part's data); a place has one set.</summary>
    public IReadOnlyList<ScrewState> AddScrews(Place place, int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        var key = KeyOf(place);
        var screws = new ScrewState[count];
        for (var index = 0; index < count; index++)
        {
            screws[index] = NewScrew();
        }

        return _fixings.TryAdd(key, new Fixing(place, screws)) ? screws : throw new ArgumentException($"'{key}' already has its screws", nameof(place));
    }

    /// <summary>The screws that hold the part at <paramref name="place"/>, in the order of the model's screw points.</summary>
    public IReadOnlyList<ScrewState> ScrewsOf(Place place) =>
        _fixings.TryGetValue(KeyOf(place), out var fixing) ? fixing.Screws : throw new ArgumentException($"'{KeyOf(place)}' has no screws", nameof(place));

    /// <summary>The places with screws of their own that hold a cage or a drive, in the order they were given.</summary>
    public IReadOnlyList<Place> ScrewedPlaces => [.. _fixings.Values.Select(fixing => fixing.Place)];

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

    /// <summary>Where <paramref name="part"/> is fitted now, read from the board's connectors and the bays (no second record is kept, R14); null when it is fitted nowhere.</summary>
    public Place? PlaceOf(IPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (Motherboard is { } board && board.IsaConnectors.FirstOrDefault(point => board.CardIn(point)?.Unit == part.Unit) is { } connector)
        {
            return IsaPlace(connector);
        }

        foreach (var bay in _bays)
        {
            if (bay.Part?.Unit == part.Unit)
            {
                return new Place(bay.Takes, bay.Point);
            }

            if (bay.Part is DriveCage cage && cage.Slots.FirstOrDefault(slot => cage.In(slot.Point)?.Unit == part.Unit) is { } inside)
            {
                return new Place(inside.Takes, inside.Point, bay.Point);
            }
        }

        return null;
    }

    /// <summary>True when the part with the id <paramref name="unit"/> is fitted in the machine (in a connector, a bay or a cage that is in a bay).</summary>
    public bool IsFitted(UnitId unit) =>
        _bays.Any(bay => bay.Part?.Unit == unit) || FittedDrives().Any(drive => drive.Unit == unit) || (Motherboard is { } board && board.IsaConnectors.Any(point => board.CardIn(point)?.Unit == unit));

    /// <summary>The part fitted at <paramref name="place"/>, or null when it is empty or the chassis has no such place.</summary>
    public IPart? PartAt(Place place)
    {
        if (place.Takes == Motherboard.IsaTakes)
        {
            return Motherboard is { } board && board.IsaConnectors.Contains(place.Point) ? board.CardIn(place.Point) : null;
        }

        if (place.Within is { } within)
        {
            return BayAt(within)?.Part is DriveCage cage ? cage.In(place.Point) : null;
        }

        return BayAt(place.Point)?.Part;
    }

    /// <summary>
    /// Takes the part out of <paramref name="place"/> (R4 to R7, R9). Refuses, nothing changing, with the cover on, with the power on, with no motherboard (a card's place), with the place empty,
    /// or with what holds the part still in (a card's bracket screw, or a screw of a cage or a drive), checked in that order; <paramref name="part"/> is the part on success, else null.
    /// A cage comes out with the drives in it, whether or not their screws are in; a drive in a cage comes out of it once its own screws are out.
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

        return place.Takes == Motherboard.IsaTakes ? TakeOutCard(place, out part) : TakeOutDrive(place, out part);
    }

    private Refusal? TakeOutCard(Place place, out IPart? part)
    {
        part = null;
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

    private Refusal? TakeOutDrive(Place place, out IPart? part)
    {
        part = null;
        if (PartAt(place) is null)
        {
            return place.Within is { } within && BayAt(within)?.Part is not DriveCage ? Refusal.NoHolder : Refusal.SlotEmpty;
        }

        if (_fixings.TryGetValue(KeyOf(place), out var fixing) && fixing.Screws.Any(screw => !screw.IsOut))
        {
            return Refusal.ScrewIn;
        }

        if (place.Within is { } holder)
        {
            var refusal = ((DriveCage)BayAt(holder)!.Part!).TryRelease(place.Point, out part);
            ChangedParts();
            return refusal;
        }

        var bay = BayAt(place.Point)!;
        part = bay.Part;
        bay.Part = null;
        ChangedParts();
        return null;
    }

    /// <summary>
    /// Fits <paramref name="part"/> in <paramref name="place"/> (still to be screwed). Refuses, nothing changing, with the cover on, with the power on, with a slot of another kind
    /// than the part fits (the rule is <see cref="SlotFit"/>), with no motherboard (a card's place), with no cage to hold a drive, or with the place taken, checked in that order.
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

        if (SlotFit.Refusal(place.Takes, part.ModelId, part.Fits) is not null)
        {
            return Refusal.WrongKind;
        }

        if (place.Takes == Motherboard.IsaTakes)
        {
            return part is not IIsaCard card ? Refusal.WrongKind : Motherboard is { } board ? board.TrySeat(place.Point, card) : Refusal.NoMotherboard;
        }

        return part is HardDisk or FloppyDrive or DriveCage ? FitDrive(place, part) : Refusal.WrongKind;
    }

    private Refusal? FitDrive(Place place, IPart part)
    {
        Refusal? refusal;
        if (place.Within is { } holder)
        {
            if (BayAt(holder)?.Part is not DriveCage cage)
            {
                return Refusal.NoHolder;
            }

            refusal = cage.Slots.Any(slot => slot.Point == place.Point && slot.Takes == place.Takes) ? cage.TryHold(place.Point, part) : Refusal.WrongKind;
        }
        else if (BayAt(place.Point) is not { } bay || bay.Takes != place.Takes)
        {
            return Refusal.WrongKind;
        }
        else
        {
            refusal = bay.Part is null ? null : Refusal.SlotTaken;
            bay.Part = refusal is null ? part : bay.Part;
        }

        if (refusal is null)
        {
            ChangedParts();
        }

        return refusal;
    }

    private Bay? BayAt(string point) => _bays.Find(bay => bay.Point == point);

    // Every drive in the machine now, a cage's included, in the order of the bays and the cage's slots: what the start-up text lists and the machine starts from.
    private IEnumerable<IPart> FittedDrives() =>
        _bays.Select(bay => bay.Part).OfType<IPart>().SelectMany(part => part is DriveCage cage ? cage.Held : [part]);

    private void ChangedParts()
    {
        Motherboard?.ForgetResults();
        PartsChanged?.Invoke();
    }

    /// <summary>The key of the screws of <paramref name="place"/>: its point, with the point of the bay that holds it in front for a place inside a cage.</summary>
    public static string KeyOf(Place place) => place.Within is null ? place.Point : $"{place.Within}/{place.Point}";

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

    private sealed class Bay(string takes, string point)
    {
        public string Takes { get; } = takes;

        public string Point { get; } = point;

        public IPart? Part { get; set; }
    }

    private sealed record Fixing(Place Place, ScrewState[] Screws);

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
