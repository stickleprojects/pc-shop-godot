using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Bios;
using PcShop.Domain.Bios;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>
/// The motherboard (change 0032): it owns its CPU and memory sockets and its ISA connectors with the card on each, and runs POST. Switching on starts the machine up:
/// after the start-up delay the power-on checks run once (<see cref="Advance"/>, <see cref="Checked"/>), and they run only while the chassis it is in gives it power.
/// What the checks found stays here: whether the monitor has a picture, and whether the machine has booted since a card was last pulled or fitted. The chassis
/// holds the board, and <see cref="Machine"/> only forwards its results and events.
/// </summary>
public sealed class Motherboard : IMotherboard
{
    /// <summary>The kind of slot a card goes in, as a part's data names it (<c>"takes": "isa"</c>).</summary>
    public const string IsaTakes = "isa";

    // Seconds are added up as doubles, so many small steps can land a rounding error short of the delay; this much short still counts as reached.
    private const double RoundingToleranceSeconds = 1e-9;

    private readonly Dictionary<string, IsaSlot> _isa = new(StringComparer.Ordinal);
    private readonly List<string> _isaConnectors;
    private readonly Dictionary<string, string?> _sockets;
    private readonly List<string> _socketNames;
    private Chassis.Chassis? _chassis;
    private double _startedUpSeconds;
    private bool _checksDone;

    /// <summary>
    /// A board with the connectors <paramref name="isaConnectors"/>, each holding its card from <paramref name="cards"/> or empty, and the sockets <paramref name="sockets"/>
    /// (the socket's name, and the id of the part in it or null); <paramref name="startUpSeconds"/> (0 or more, finite) is the time from switch-on to the power-on checks.
    /// </summary>
    public Motherboard(IReadOnlyList<string> isaConnectors, IReadOnlyDictionary<string, IIsaCard> cards, IReadOnlyDictionary<string, string?> sockets, double startUpSeconds)
    {
        ArgumentNullException.ThrowIfNull(isaConnectors);
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(sockets);
        if (!double.IsFinite(startUpSeconds) || startUpSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startUpSeconds), "the start-up delay must be a number of seconds, 0 or more");
        }

        if (isaConnectors.Distinct().Count() != isaConnectors.Count)
        {
            throw new ArgumentException("a connector is named twice", nameof(isaConnectors));
        }

        if (cards.Keys.FirstOrDefault(connector => !isaConnectors.Contains(connector)) is { } unknown)
        {
            throw new ArgumentException($"the board has no connector '{unknown}' for its card", nameof(cards));
        }

        StartUpSeconds = startUpSeconds;
        _isaConnectors = [.. isaConnectors];
        _sockets = new Dictionary<string, string?>(sockets, StringComparer.Ordinal);
        _socketNames = [.. sockets.Keys];
        foreach (var connector in _isaConnectors)
        {
            var slot = cards.TryGetValue(connector, out var card) ? IsaSlot.WithFitted(card) : new IsaSlot();
            slot.Changed += OnCardChanged;
            _isa.Add(connector, slot);
        }
    }

    /// <summary>Raised after the power or a card changes, and when the power-on checks give their result.</summary>
    public event Action? Changed;

    /// <summary>Raised once per switch-on, when the start-up delay is over and the power-on checks have run, with their result.</summary>
    public event Action<PostResult>? Checked;

    /// <inheritdoc/>
    public IReadOnlyList<string> IsaConnectors => _isaConnectors;

    /// <inheritdoc/>
    public IReadOnlyList<string> Sockets => _socketNames;

    /// <summary>How long the board takes from switch-on to its power-on checks, in seconds.</summary>
    public double StartUpSeconds { get; }

    /// <inheritdoc/>
    public bool HasPower => _chassis?.HasPower ?? false;

    /// <summary>True from switch-on until the power-on checks have run: the board has power, but there is no result yet.</summary>
    public bool IsStartingUp => HasPower && !_checksDone;

    /// <summary>True while the monitor has a picture: set to POST's result when the power-on checks run, and cleared at power-off. Changes to a card while it runs leave it as it was.</summary>
    public bool HasPicture { get; private set; }

    /// <summary>
    /// True once the machine has booted with its cards as they are now; pulling or fitting a card clears it, doing up or undoing its screw does not (R10). Only the power-on checks
    /// set it, never the switch-on itself, so an earlier boot still counts during a later start-up delay.
    /// </summary>
    public bool BootedSinceChange { get; private set; }

    /// <summary>
    /// True once the monitor has had a picture with the cards as they are now; pulling or fitting a card clears it, its screw does not. Like
    /// <see cref="BootedSinceChange"/> it is set only by the power-on checks and kept when the power goes off, so it is not <see cref="HasPicture"/>.
    /// </summary>
    public bool ShowedPictureSinceChange { get; private set; }

    /// <summary>The board built from the job's board, <paramref name="board"/> with the parts fitted in it: its ISA connectors (the slots that take a card), the card in each, and its other sockets with their parts.</summary>
    /// <exception cref="InvalidOperationException">A part sits on a connector and is not a card the game knows; the job's data is checked for that.</exception>
    public static Motherboard From(FittedPart board, double startUpSeconds)
    {
        ArgumentNullException.ThrowIfNull(board);
        var connectors = board.Part.Slots.Where(slot => slot.Takes == IsaTakes).Select(slot => slot.Point).ToList();
        var cards = new Dictionary<string, IIsaCard>();
        foreach (var fitted in board.Parts.Where(fitted => connectors.Contains(fitted.Slot)))
        {
            cards.Add(fitted.Slot, CardKinds.IsaCardFrom(fitted) ?? throw new InvalidOperationException($"{fitted.Part.Id} is not a card the game knows"));
        }

        var sockets = board.Part.Slots.Where(slot => slot.Takes != IsaTakes).ToDictionary(slot => slot.Point, slot => board.Parts.FirstOrDefault(fitted => fitted.Slot == slot.Point)?.Part.Id);
        return new Motherboard(connectors, cards, sockets, startUpSeconds);
    }

    /// <inheritdoc/>
    public string? PartIn(string socket)
    {
        ArgumentNullException.ThrowIfNull(socket);
        return _sockets.TryGetValue(socket, out var id) ? id : throw new ArgumentException($"the board has no socket '{socket}'", nameof(socket));
    }

    /// <inheritdoc/>
    public IIsaCard? CardIn(string connector) => SlotAt(connector).Card;

    /// <inheritdoc/>
    public StageAnswer AnswerAt(PostStage stage)
    {
        if (!Enum.IsDefined(stage))
        {
            throw new ArgumentOutOfRangeException(nameof(stage), stage, "a stage the board does not know");
        }

        var answers = _isa.Values.Select(slot => slot.Card?.AnswerAt(stage)).OfType<StageAnswer>().ToList();
        if (answers.Count == 0)
        {
            return stage == PostStage.Video ? StageAnswer.Dead : StageAnswer.Healthy;
        }

        return new StageAnswer(answers.All(answer => answer.Passes), answers.Any(answer => answer.ShowsPicture));
    }

    /// <summary>What POST makes of the machine as it is now: the power-on checks, run in order over what the board answers, starting from the chassis's first hard disk.</summary>
    public PostResult Post() => PowerOnChecks.Run(AnswerAt, _chassis?.HardDisks ?? []);

    /// <summary>
    /// Lets <paramref name="seconds"/> of play time pass. While the board is starting up they count towards the start-up delay, and when it is
    /// reached the power-on checks run once: the monitor gets its picture or not, <see cref="BootedSinceChange"/> and <see cref="ShowedPictureSinceChange"/> are set by what the checks found, and
    /// <see cref="Checked"/> is raised with the result. Otherwise nothing happens. The cards are judged at that moment. A negative or non-finite time is a programming error.
    /// </summary>
    public void Advance(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), "the time to pass must be a number of seconds, 0 or more");
        }

        if (!IsStartingUp)
        {
            return;
        }

        _startedUpSeconds += seconds;
        if (_startedUpSeconds + RoundingToleranceSeconds < StartUpSeconds)
        {
            return;
        }

        var result = Post();
        _checksDone = true;
        HasPicture = result.ShowsPicture;
        ShowedPictureSinceChange = result.ShowsPicture;
        BootedSinceChange = result.Boots;
        Changed?.Invoke();
        Checked?.Invoke(result);
    }

    /// <summary>The chassis the board is fitted in: it supplies the power and holds the drives. A board is fitted once.</summary>
    internal void FitIn(Chassis.Chassis chassis)
    {
        ArgumentNullException.ThrowIfNull(chassis);
        _chassis = _chassis is null ? chassis : throw new InvalidOperationException("the board is already fitted in a chassis");
    }

    /// <summary>The chassis says its switch or its mains changed: without power there is no picture and no delay under way; with it, the start-up has just begun.</summary>
    internal void OnPowerChanged()
    {
        if (!HasPower)
        {
            HasPicture = false;
        }

        _startedUpSeconds = 0;
        _checksDone = false;
        Changed?.Invoke();
    }

    /// <summary>Seats <paramref name="card"/> on <paramref name="connector"/> (still to be screwed); refuses with <see cref="Refusal.SlotTaken"/> when the connector holds a card.</summary>
    internal Refusal? TrySeat(string connector, IIsaCard card) => SlotAt(connector).TrySeat(card);

    /// <summary>Lifts the card off <paramref name="connector"/>; refuses with <see cref="Refusal.SlotEmpty"/> when it holds none.</summary>
    internal Refusal? TryRemove(string connector, out IIsaCard? card) => SlotAt(connector).TryRemove(out card);

    private IsaSlot SlotAt(string connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        return _isa.TryGetValue(connector, out var slot) ? slot : throw new ArgumentException($"the board has no connector '{connector}'", nameof(connector));
    }

    private void OnCardChanged()
    {
        BootedSinceChange = false;
        ShowedPictureSinceChange = false;
        Changed?.Invoke();
    }
}
