using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Bios;
using PcShop.Domain.Bios;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>
/// The motherboard (change 0032): it owns its CPU and memory sockets and its ISA connectors with the card on each, and runs POST. Switching on starts the machine up:
/// after the start-up delay the power-on checks run once (<see cref="Advance"/>, <see cref="Checked"/>), and they run only while the chassis it is in gives it power.
/// What the checks found stays here: whether the monitor has a picture, and whether the machine has booted since a card was last pulled or fitted. The chassis
/// holds the board, and <see cref="Machine"/> only forwards its results and events.
/// </summary>
public sealed class Motherboard : IMotherboard, IPart, IConnectorOwner
{
    /// <summary>The kind of slot a motherboard fits, as its data names it.</summary>
    public const string SlotKind = "motherboard";

    /// <summary>The model of the motherboard the game ships.</summary>
    public const string ModelOfShipped = "base/motherboard/mb386";

    /// <summary>The kind of slot a card goes in, as a part's data names it (<c>"takes": "isa"</c>).</summary>
    public const string IsaTakes = "isa";

    // Seconds are added up as doubles, so many small steps can land a rounding error short of the delay; this much short still counts as reached.
    private const double RoundingToleranceSeconds = 1e-9;

    private readonly Dictionary<string, IsaSlot> _isa;
    private readonly BoardLayout _layout;
    private Chassis.Chassis? _chassis;
    private double _startedUpSeconds;
    private bool _checksDone;

    /// <summary>
    /// A board with the connectors <paramref name="isaConnectors"/>, each holding its card from <paramref name="cards"/> or empty, and the sockets <paramref name="sockets"/>
    /// (the socket's name, and the id of the part in it or null); <paramref name="startUpSeconds"/> (0 or more, finite) is the time from switch-on to the power-on checks.
    /// </summary>
    public Motherboard(IReadOnlyList<string> isaConnectors, IReadOnlyDictionary<string, IIsaCard> cards, IReadOnlyDictionary<string, string?> sockets, double startUpSeconds)
        : this(new BoardLayout(isaConnectors, cards, sockets), startUpSeconds)
    {
    }

    /// <summary>A board laid out as <paramref name="layout"/> says, with the start-up delay <paramref name="startUpSeconds"/> (0 or more, finite).</summary>
    public Motherboard(BoardLayout layout, double startUpSeconds)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!double.IsFinite(startUpSeconds) || startUpSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startUpSeconds), "the start-up delay must be a number of seconds, 0 or more");
        }

        StartUpSeconds = startUpSeconds;
        _layout = layout;
        Connectors = Cables.ConnectorSpec.MakeAll(layout.Connectors);
        _isa = new Dictionary<string, IsaSlot>(layout.IsaConnectors.Count, StringComparer.Ordinal);
        foreach (var connector in layout.IsaConnectors)
        {
            var slot = layout.Cards.TryGetValue(connector, out var card) ? IsaSlot.WithFitted(card.Fresh()) : new IsaSlot();
            slot.Changed += OnCardChanged;
            _isa.Add(connector, slot);
        }
    }

    /// <inheritdoc/>
    public required UnitId Unit { get; init; }

    /// <inheritdoc/>
    public string ModelId { get; init; } = ModelOfShipped;

    /// <inheritdoc/>
    public string? Fits { get; init; } = SlotKind;

    /// <summary>Raised after the power or a card changes, and when the power-on checks give their result.</summary>
    public event Action? Changed;

    /// <summary>Raised once per switch-on, when the start-up delay is over and the power-on checks have run, with their result.</summary>
    public event Action<PostResult>? Checked;

    /// <inheritdoc/>
    public IReadOnlyList<string> IsaConnectors => _layout.IsaConnectors;

    /// <inheritdoc/>
    public IReadOnlyList<string> Sockets => _layout.SocketNames;

    /// <summary>The board's power connectors, P8 and P9 on the shipped board, where the supply's leads plug in (change 0038).</summary>
    public IReadOnlyList<Connector> Connectors { get; }

    /// <summary>True when every power connector of the board holds a live plug (P8 and P9 on the shipped board), or the board has none (a machine without cables).</summary>
    public bool HasBothLeads
    {
        get
        {
            // a loop and no LINQ here and in Supplies: the power-on checks ask at every boot, and the engine's speed test plays hundreds of thousands
            for (var index = 0; index < Connectors.Count; index++)
            {
                if (Connectors[index] is { Rails.Count: > 0, IsLive: false })
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Rails => [.. PowerRails.All.Where(Supplies)];

    // True when a live power connector carries the rail into the board, or the board has no power connectors (a machine without cables) and the rail is one a supply has.
    private bool Supplies(string rail)
    {
        var hasPowerConnectors = false;
        for (var index = 0; index < Connectors.Count; index++)
        {
            var connector = Connectors[index];
            if (connector.Rails.Count > 0)
            {
                hasPowerConnectors = true;
                if (connector.IsLive && Has(connector.Rails, rail))
                {
                    return true;
                }
            }
        }

        return !hasPowerConnectors && Has(PowerRails.All, rail);
    }

    private static bool Has(IReadOnlyList<string> rails, string rail)
    {
        for (var index = 0; index < rails.Count; index++)
        {
            if (rails[index] == rail)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The cards on the board's connectors, in the order of the connectors.</summary>
    public IEnumerable<IIsaCard> Cards => _isa.Values.Select(slot => slot.Card).OfType<IIsaCard>();

    /// <inheritdoc/>
    public bool Feeds(IIsaCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        var draws = card.Rails;
        for (var index = 0; index < draws.Count; index++)
        {
            if (!Supplies(draws[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>True while a drive controller card is on one of the board's connectors; the start-up text has its line only then (R12).</summary>
    public bool HasDriveController => _isa.Values.Any(slot => slot.Card is DriveControllerCard);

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

    /// <summary>The board built from the job's board, <paramref name="board"/> with the parts fitted in it (see <see cref="BoardLayout.From"/>).</summary>
    /// <exception cref="InvalidOperationException">A part sits on a connector and is not a card the game knows; the job's data is checked for that.</exception>
    public static Motherboard From(FittedPart board, double startUpSeconds, UnitIds ids) =>
        new(BoardLayout.From(board, ids), startUpSeconds) { Unit = ids.Next(), ModelId = board.Part.Id, Fits = board.Part.Fits };

    /// <inheritdoc/>
    public string? PartIn(string socket)
    {
        ArgumentNullException.ThrowIfNull(socket);
        return _layout.Sockets.TryGetValue(socket, out var id) ? id : throw new ArgumentException($"the board has no socket '{socket}'", nameof(socket));
    }

    /// <inheritdoc/>
    public IIsaCard? CardIn(string connector) => SlotAt(connector).Card;

    /// <inheritdoc/>
    public StageAnswer AnswerAt(PostStage stage)
    {
        if (!PowerOnChecks.Stages.Contains(stage))
        {
            throw new ArgumentOutOfRangeException(nameof(stage), stage, "a stage the board does not know");
        }

        // a board without both its power leads in does not start, whatever is on it (Kieron, 21 Dec 2026: "a base requirement on the mobo to have both rails powered"); a card the board
        // does not feed with every rail it draws gives no answer (R5)
        if (stage == PostStage.Power && !HasBothLeads)
        {
            return StageAnswer.Dead;
        }

        var any = false;
        var passes = true;
        var shows = false;
        foreach (var slot in _isa.Values)
        {
            if (slot.Card is { } card && Feeds(card) && card.AnswerAt(stage) is { } answer)
            {
                any = true;
                passes &= answer.Passes;
                shows |= answer.ShowsPicture;
            }
        }

        if (!any)
        {
            return stage == PostStage.Video ? StageAnswer.Dead : StageAnswer.Healthy;
        }

        return new StageAnswer(passes, shows);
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

    /// <summary>The chassis the board is fitted in: it supplies the power and holds the drives. A board is fitted in one chassis at a time.</summary>
    internal void FitIn(Chassis.Chassis chassis)
    {
        ArgumentNullException.ThrowIfNull(chassis);
        _chassis = _chassis is null ? chassis : throw new InvalidOperationException("the board is already fitted in a chassis");
        _startedUpSeconds = 0;
        _checksDone = false;
    }

    /// <summary>The board comes out of its chassis: it has no power and no picture, and what it had found no longer holds.</summary>
    internal void TakeOutOf()
    {
        _chassis = null;
        HasPicture = false;
        _startedUpSeconds = 0;
        _checksDone = false;
        BootedSinceChange = false;
        ShowedPictureSinceChange = false;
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

    /// <summary>A cable was plugged in or pulled out: what the machine has booted with is not what it has now, as when a card is pulled or fitted.</summary>
    internal void OnWiringChanged() => OnCardChanged();

    /// <summary>A drive or a cage was taken out or fitted: what the machine had found no longer holds (the same as for a card), so it has not booted or shown a picture since the change.</summary>
    internal void ForgetResults()
    {
        BootedSinceChange = false;
        ShowedPictureSinceChange = false;
    }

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
