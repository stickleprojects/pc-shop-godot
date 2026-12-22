using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Boot;
using PcShop.Core.Cables;
using PcShop.Core.Parts;
using PcShop.Domain.Boot;
using PcShop.Domain.Cables;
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
public sealed class Chassis : IChassis, IPart
{
    /// <summary>The kind of slot the case fits: the desk's (change 0036, R18).</summary>
    public const string DeskTakes = "case";

    /// <summary>The model of the case the game ships.</summary>
    public const string ModelOfShipped = "base/case/at-desktop";

    /// <summary>The point of the case's slot for the power supply, as the case's data names it.</summary>
    public const string SupplyPoint = "slot.power_supply";

    /// <summary>The point of the case's slot for the motherboard, as the case's data names it.</summary>
    public const string BoardPoint = "slot.motherboard";

    /// <summary>The point of the power supply's slot for its fan, as the supply's data names it: the fan stays on the supply (R11).</summary>
    public const string FanPoint = "slot.fan";

    /// <summary>The name of the desk's one place.</summary>
    public const string DeskPoint = "desk";

    private readonly ScrewState[] _coverScrews;
    private readonly Dictionary<string, BracketEntry> _bracketScrews = new(StringComparer.Ordinal);
    private int _cardsCameWith;
    private readonly Dictionary<string, Fixing> _fixings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<string>> _inTheWay = new(StringComparer.Ordinal);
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
        IsOnDesk = true;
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

    /// <summary>Raised after a cable is plugged in or pulled out (change 0038).</summary>
    public event Action? WiringChanged;

    /// <summary>The machine's cables, in the order of their types; none until <see cref="Wire"/> gives it some, and none in a machine at a hint level without cables.</summary>
    public IReadOnlyList<Cable> Cables { get; private set; } = [];

    /// <summary>Every part of the chassis that owns connectors, in the order the cables are shared out: the supply, the board, the cards on it, the hard disks, the floppy drives.</summary>
    public IReadOnlyList<IConnectorOwner> ConnectorOwners =>
    [
        .. PowerSupply is null ? [] : new[] { PowerSupply },
        .. Motherboard is null ? [] : new IConnectorOwner[] { Motherboard }.Concat(Motherboard.Cards.OfType<IConnectorOwner>()),
        .. HardDisks,
        .. FloppyDrives,
    ];

    /// <inheritdoc/>
    public required UnitId Unit { get; init; }

    /// <inheritdoc/>
    public string ModelId { get; init; } = ModelOfShipped;

    /// <inheritdoc/>
    public string? Fits { get; init; } = DeskTakes;

    /// <summary>The place of the case: the desk, which takes a case (R18).</summary>
    public static Place DeskPlace { get; } = new(DeskTakes, DeskPoint);

    /// <summary>The place of the power supply in the case.</summary>
    public static Place SupplyPlace { get; } = new(PowerSupply.SlotKind, SupplyPoint);

    /// <summary>The place of the motherboard in the case.</summary>
    public static Place BoardPlace { get; } = new(Motherboard.SlotKind, BoardPoint);

    /// <summary>True while the case stands on the desk. With it off the desk (in the bin, or in the hand), nothing can be fitted or taken out: the case goes on the desk first (R18). The desk is the case's place, so this is its own answer, not a second record.</summary>
    public bool IsOnDesk { get; private set; }

    /// <summary>The power supply, with its mains inlet; null for a chassis that has none, or while it is out.</summary>
    public PowerSupply? PowerSupply { get; private set; }

    IPowerSupply? IChassis.PowerSupply => PowerSupply;

    /// <summary>The motherboard, with its sockets, its ISA connectors and POST; null for a chassis that has none, or while it is out.</summary>
    public Motherboard? Motherboard { get; private set; }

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
    public IReadOnlyList<ScrewState> Screws => [.. _coverScrews, .. LiveBracketScrews(), .. _fixings.Values.SelectMany(fixing => fixing.Screws)];

    /// <inheritdoc/>
    public bool CoverLocked => CoverScrewsIn > 0;

    /// <inheritdoc/>
    public bool CoverClosed => Cover.IsClosed;

    /// <inheritdoc/>
    public int CoverScrewsIn => _coverScrews.Count(screw => !screw.IsOut);

    /// <inheritdoc/>
    public int CoverScrewCount => _coverScrews.Length;

    /// <inheritdoc/>
    public bool AllScrewsIn
    {
        get
        {
            // loops, not LINQ: every screw put back asks this, and the engine speed test plays the job many times
            foreach (var screw in _coverScrews)
            {
                if (screw.IsOut)
                {
                    return false;
                }
            }

            foreach (var (connector, bracket) in _bracketScrews)
            {
                if (bracket.Screw.IsOut && (bracket.CameWith || Motherboard?.CardIn(connector) is not null))
                {
                    return false;
                }
            }

            foreach (var fixing in _fixings.Values)
            {
                foreach (var screw in fixing.Screws)
                {
                    if (screw.IsOut)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }

    /// <summary>
    /// Gives the machine the cables its parts' connectors call for (<see cref="MachineWiring.Build"/>), the ones <paramref name="loose"/> names with every plug out and the rest plugged in;
    /// from then every connector needs its plug. A chassis is wired once, and a chassis never wired has no cables and needs none: a fitted part counts as connected, as before.
    /// </summary>
    public void Wire(IReadOnlyList<CableType> types, IReadOnlyCollection<string> loose)
    {
        if (Cables.Count > 0)
        {
            throw new InvalidOperationException("the chassis is wired already");
        }

        Cables = MachineWiring.Build(ConnectorOwners, types, loose);
    }

    /// <summary>Removes <paramref name="cable"/> whole (change 0038): every plug comes out. A cable that is out already: nothing changes.</summary>
    public void RemoveCable(Cable cable)
    {
        ArgumentNullException.ThrowIfNull(cable);
        Own(cable);
        if (cable.Plugs.Any(plug => plug.IsPluggedIn))
        {
            foreach (var plug in cable.Plugs)
            {
                plug.Unplug();
            }

            RaiseWiringChanged();
        }
    }

    /// <summary>
    /// Connects the cable that belongs to <paramref name="connector"/> (change 0038): every plug that is out goes into the connector it belongs in. Refused with <see cref="Refusal.NoCableHere"/> when
    /// no cable belongs to the connector (the supply's spare outlet); a connector that holds a plug already changes nothing.
    /// </summary>
    public Refusal? Connect(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        var cable = Cables.FirstOrDefault(entry => entry.Plugs.Any(plug => plug.Home == connector));
        if (cable is null)
        {
            return Refusal.NoCableHere;
        }

        if (connector.IsPluggedIn)
        {
            return null;
        }

        foreach (var plug in cable.Plugs.Where(plug => !plug.IsPluggedIn))
        {
            if (plug.TryPlugIn(plug.Home!) is { } refusal)
            {
                throw new InvalidOperationException($"the cable '{cable.Id}' does not go back in '{plug.Home!.Id}': {refusal.Reason()}");
            }
        }

        RaiseWiringChanged();
        return null;
    }

    private void Own(Cable cable)
    {
        if (!Cables.Contains(cable))
        {
            throw new ArgumentException($"the cable '{cable.Id}' is not in this chassis", nameof(cable));
        }
    }

    // The board hears first, as it does of power, so that whoever listens to the chassis finds the board in step.
    private void RaiseWiringChanged()
    {
        Motherboard?.OnWiringChanged();
        WiringChanged?.Invoke();
    }

    /// <summary>Gives the chassis the bracket screw, in, of the card the machine came with at <paramref name="connector"/>; a connector has one.</summary>
    public ScrewState AddBracketScrew(string connector)
    {
        ArgumentException.ThrowIfNullOrEmpty(connector);
        var screw = NewScrew();
        if (!_bracketScrews.TryAdd(connector, new BracketEntry(screw, true)))
        {
            throw new ArgumentException($"'{connector}' already has a bracket screw", nameof(connector));
        }

        _cardsCameWith++;
        return screw;
    }

    /// <summary>How many bracket screws the chassis has for the cards the machine came with: one for each.</summary>
    public int BracketScrewCount => _cardsCameWith;

    // The bracket screws that count now: those of the cards the machine came with (an empty connector is a card missing), and of a connector a card is fitted in that the machine had none in.
    private IEnumerable<ScrewState> LiveBracketScrews() => _bracketScrews.Where(entry => entry.Value.CameWith || Motherboard?.CardIn(entry.Key) is not null).Select(entry => entry.Value.Screw);

    private sealed record BracketEntry(ScrewState Screw, bool CameWith);

    /// <summary>
    /// True while every card the machine came with is in its connector and every card fitted is held by its bracket screw (R13): a connector the machine had a card in is a card's place, so an empty one
    /// is a card missing; a screw out is a card loose, in any connector (a card fitted in another connector comes with a screw that is out until it is screwed in). Read from the board's connectors and the screws, no second record.
    /// </summary>
    public bool CardsHeld
    {
        get
        {
            foreach (var (connector, bracket) in _bracketScrews)
            {
                if (Motherboard?.CardIn(connector) is null ? bracket.CameWith : bracket.Screw.IsOut)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>
    /// True while every part the machine came with that is held by screws is in its place and has all of them in (R13): the cards by their bracket screws, the cage and each drive by theirs.
    /// A place with screws is a part's place, so an empty one is a part missing and a screw out is a part loose. Read from the board, the bays and the screws, no second record.
    /// </summary>
    public bool PartsHeld => IsOnDesk && CardsHeld && _fixings.Values.All(fixing => PartAt(fixing.Place) is not null && fixing.Screws.All(screw => !screw.IsOut));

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

    /// <summary>
    /// Says which kinds of slot hold the part at <paramref name="place"/> down by being in its way (<paramref name="takes"/>, from the part's data): while any part is fitted in a slot of
    /// one of those kinds, the part at <paramref name="place"/> cannot be taken out (R5). A place has one list; an empty list is no list.
    /// </summary>
    public void AddInTheWay(Place place, IReadOnlyList<string> takes)
    {
        ArgumentNullException.ThrowIfNull(takes);
        if (takes.Count > 0 && !_inTheWay.TryAdd(KeyOf(place), takes))
        {
            throw new ArgumentException($"'{KeyOf(place)}' already has its list of what is in the way", nameof(place));
        }
    }

    /// <summary>The bracket screw of the card at <paramref name="connector"/>.</summary>
    public ScrewState BracketScrew(string connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        return _bracketScrews.TryGetValue(connector, out var bracket) ? bracket.Screw : throw new ArgumentException($"'{connector}' has no bracket screw", nameof(connector));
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
        if (part.Unit == Unit)
        {
            return IsOnDesk ? DeskPlace : null;
        }

        if (PowerSupply?.Unit == part.Unit)
        {
            return SupplyPlace;
        }

        if (Motherboard?.Unit == part.Unit)
        {
            return BoardPlace;
        }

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
        (unit == Unit && IsOnDesk) || PowerSupply?.Unit == unit || Motherboard?.Unit == unit || _bays.Any(bay => bay.Part?.Unit == unit) || FittedDrives().Any(drive => drive.Unit == unit) || (Motherboard is { } board && board.IsaConnectors.Any(point => board.CardIn(point)?.Unit == unit));

    /// <summary>The part fitted at <paramref name="place"/>, or null when it is empty or the chassis has no such place.</summary>
    public IPart? PartAt(Place place)
    {
        if (place == DeskPlace)
        {
            return IsOnDesk ? this : null;
        }

        if (place == SupplyPlace)
        {
            return PowerSupply;
        }

        if (place == BoardPlace)
        {
            return Motherboard;
        }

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
        if (StaysOnParent(place))
        {
            return Refusal.StaysOnParent;
        }

        if (place != DeskPlace && !IsOnDesk)
        {
            return Refusal.NoCase;
        }

        if (Reach() is { } outOfReach)
        {
            return outOfReach;
        }

        if (HasPower)
        {
            return Refusal.PowerMustBeOff;
        }

        if (place != DeskPlace && HasCableIn(PartAt(place)))
        {
            return Refusal.CablesPlugged;
        }

        if (place == DeskPlace)
        {
            return TakeOffDesk(out part);
        }

        if (place == SupplyPlace || place == BoardPlace)
        {
            return TakeOutHeavy(place, out part);
        }

        return place.Takes == Motherboard.IsaTakes ? TakeOutCard(place, out part) : TakeOutDrive(place, out part);
    }

    // A cable is in the part, or in a drive the cage holds: what comes out takes its contents with it, and no cable comes out by hand.
    private static bool HasCableIn(IPart? part) =>
        part is IConnectorOwner { Connectors: var held } && held.Any(connector => connector.IsPluggedIn)
        || part is DriveCage cage && cage.Held.Any(HasCableIn);

    // The processor, the memory and the fan stay on what they are fitted to (R11): their sockets are the board's and the supply's own.
    private bool StaysOnParent(Place place) =>
        (Motherboard?.Sockets.Contains(place.Point) ?? false) || place.Point == FanPoint;

    // The case comes off the desk once nothing is fitted in it (R18): every part is in the bin first.
    private Refusal? TakeOffDesk(out IPart? part)
    {
        part = null;
        if (!IsOnDesk)
        {
            return Refusal.SlotEmpty;
        }

        if (PowerSupply is not null || Motherboard is not null || _bays.Any(bay => bay.Part is not null))
        {
            return Refusal.InTheWay;
        }

        IsOnDesk = false;
        part = this;
        ChangedParts();
        return null;
    }

    // The power supply and the motherboard: held by their screws and by what is in their way (R5, R6), then out.
    private Refusal? TakeOutHeavy(Place place, out IPart? part)
    {
        part = PartAt(place);
        if (part is null)
        {
            return Refusal.SlotEmpty;
        }

        if (InTheWay(place))
        {
            part = null;
            return Refusal.InTheWay;
        }

        if (_fixings.TryGetValue(KeyOf(place), out var fixing) && fixing.Screws.Any(screw => !screw.IsOut))
        {
            part = null;
            return Refusal.ScrewIn;
        }

        if (place == SupplyPlace)
        {
            PowerSupply!.Changed -= OnMainsChanged;
            PowerSupply = null;
            IsSwitchedOn = false;
            ChangedParts();
            RaisePowerChanged();
            return null;
        }

        Motherboard!.TakeOutOf();
        Motherboard = null;
        ChangedParts();
        return null;
    }

    // True while a part is fitted in a slot of a kind that the part at the place lists as in its way.
    private bool InTheWay(Place place) =>
        _inTheWay.TryGetValue(KeyOf(place), out var takes) && FittedPlaces().Any(fitted => fitted != place && takes.Contains(fitted.Takes));

    /// <summary>Every place in the machine that has a part fitted in it now: the cards, the supply, the bays and the slots of a cage in a bay, the board. Read from the owners, in no particular order.</summary>
    public IEnumerable<Place> FittedPlaces()
    {
        if (Motherboard is { } board)
        {
            yield return BoardPlace;
            foreach (var connector in board.IsaConnectors.Where(point => board.CardIn(point) is not null))
            {
                yield return IsaPlace(connector);
            }
        }

        if (PowerSupply is not null)
        {
            yield return SupplyPlace;
        }

        foreach (var bay in _bays.Where(bay => bay.Part is not null))
        {
            yield return new Place(bay.Takes, bay.Point);
            if (bay.Part is DriveCage cage)
            {
                foreach (var slot in cage.Slots.Where(slot => cage.In(slot.Point) is not null))
                {
                    yield return new Place(slot.Takes, slot.Point, bay.Point);
                }
            }
        }
    }

    /// <summary>
    /// Every place the machine has, filled or empty: the desk, the supply's and the board's slots, the board's ISA connectors (when a board is fitted), the bays and the slots of a cage in a bay.
    /// Read from the owners, as <see cref="FittedPlaces"/> is; the processor, memory and fan sockets are not among them, for those parts stay where they are (R11).
    /// </summary>
    public IEnumerable<Place> Places()
    {
        yield return DeskPlace;
        yield return SupplyPlace;
        yield return BoardPlace;
        if (Motherboard is { } board)
        {
            foreach (var connector in board.IsaConnectors)
            {
                yield return IsaPlace(connector);
            }
        }

        foreach (var bay in _bays)
        {
            yield return new Place(bay.Takes, bay.Point);
            if (bay.Part is DriveCage cage)
            {
                foreach (var slot in cage.Slots)
                {
                    yield return new Place(slot.Takes, slot.Point, bay.Point);
                }
            }
        }
    }

    private Refusal? TakeOutCard(Place place, out IPart? part)
    {
        part = null;
        if (Motherboard is not { } board)
        {
            return Refusal.NoMotherboard;
        }

        // every card fitted has a bracket screw (R13), that of the card the machine came with or the one made when a card was fitted in another connector
        if (board.CardIn(place.Point) is not null && _bracketScrews.ContainsKey(place.Point) && Secure(place.Point) is null)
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
        if (StaysOnParent(place))
        {
            // a part of another kind than the socket takes is refused as that, not as "stays where it is fitted"
            return SlotFit.Refusal(place.Takes, part.ModelId, part.Fits) is not null ? Refusal.WrongKind : Refusal.StaysOnParent;
        }

        if (place == DeskPlace)
        {
            return SlotFit.Refusal(place.Takes, part.ModelId, part.Fits) is not null || part.Unit != Unit ? Refusal.WrongKind : PutOnDesk();
        }

        if (!IsOnDesk)
        {
            return Refusal.NoCase;
        }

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

        if (place == SupplyPlace || place == BoardPlace)
        {
            return FitHeavy(place, part);
        }

        if (place.Takes == Motherboard.IsaTakes)
        {
            return part is not IIsaCard card ? Refusal.WrongKind : Motherboard is { } board ? SeatCard(board, place.Point, card) : Refusal.NoMotherboard;
        }

        return part is HardDisk or FloppyDrive or DriveCage ? FitDrive(place, part) : Refusal.WrongKind;
    }

    // A card fitted in a connector the machine had no card in gets a bracket screw there, out until it is screwed in (R13); one connector keeps its screw for good, so a card taken out and fitted again meets the same screw.
    private Refusal? SeatCard(Motherboard board, string connector, IIsaCard card)
    {
        // made before the seating, which tells the listeners: the screw is there when they look for it, and counts for nothing while no card stands in the connector
        if (!_bracketScrews.ContainsKey(connector))
        {
            var screw = NewScrew();
            screw.Hold(_holdSeconds);
            _bracketScrews.Add(connector, new BracketEntry(screw, false));
        }

        return board.TrySeat(connector, card);
    }

    // The case goes back on the desk, still with the cover as it was.
    private Refusal? PutOnDesk()
    {
        if (IsOnDesk)
        {
            return Refusal.SlotTaken;
        }

        IsOnDesk = true;
        ChangedParts();
        return null;
    }

    // The power supply or the motherboard goes in its slot (still to be screwed): the slot is empty, and the part is the kind the slot takes.
    private Refusal? FitHeavy(Place place, IPart part)
    {
        if (PartAt(place) is not null)
        {
            return Refusal.SlotTaken;
        }

        if (place == SupplyPlace && part is PowerSupply supply)
        {
            PowerSupply = supply;
            supply.Changed += OnMainsChanged;
            ChangedParts();
            RaisePowerChanged();
            return null;
        }

        if (place == BoardPlace && part is Motherboard board)
        {
            Motherboard = board;
            board.FitIn(this);
            ChangedParts();
            return null;
        }

        return Refusal.WrongKind;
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
