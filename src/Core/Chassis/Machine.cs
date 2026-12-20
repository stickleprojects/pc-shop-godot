using System;
using System.Collections.Generic;
using PcShop.Core.Bios;
using PcShop.Core.Boot;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;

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
/// The machine on the bench (R3): power, the power supply, the ISA slot with its card, the drives, and what POST makes of them. The result depends
/// only on the parts as they are now, never on the order of play. Switching on starts the machine up: the power LED and the fan come on at once,
/// and after the start-up delay the power-on checks run once (<see cref="Advance"/>, <see cref="Checked"/>). Every action that touches the card
/// goes through a guard here that returns a <see cref="Refusal"/> and changes nothing when it refuses (R11). The cover and every screw belong to the
/// chassis (<see cref="Chassis"/>, change 0032); the slot is the machine's own, reached only through those guards.
/// </summary>
public sealed class Machine
{
    // Seconds are added up as doubles, so many small steps can land a rounding error short of the delay; this much short still counts as reached.
    private const double RoundingToleranceSeconds = 1e-9;

    private readonly IsaSlot _slot;
    private double _startedUpSeconds;
    private bool _checksDone;

    /// <summary>
    /// A machine in <paramref name="chassis"/> with <paramref name="powerSupply"/>, <paramref name="drives"/> (at least one) and a slot at <paramref name="cardConnector"/>
    /// that holds <paramref name="fitted"/>, with the power off. The chassis must already have that connector's bracket screw.
    /// <paramref name="startUpSeconds"/> (0 or more, finite) is the time from switch-on to the power-on checks.
    /// </summary>
    public Machine(Chassis chassis, PowerSupply powerSupply, Card fitted, string cardConnector, IReadOnlyList<HardDisk> drives, double startUpSeconds = 0)
    {
        ArgumentNullException.ThrowIfNull(chassis);
        ArgumentNullException.ThrowIfNull(powerSupply);
        ArgumentNullException.ThrowIfNull(drives);
        chassis.BracketScrew(cardConnector); // throws when the chassis has none
        if (drives.Count == 0)
        {
            throw new ArgumentException("the machine needs at least one drive", nameof(drives));
        }

        if (!double.IsFinite(startUpSeconds) || startUpSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startUpSeconds), "the start-up delay must be a number of seconds, 0 or more");
        }

        Chassis = chassis;
        CardConnector = cardConnector;
        PowerSupply = powerSupply;
        Drives = drives;
        StartUpSeconds = startUpSeconds;
        _slot = IsaSlot.WithFitted(fitted);
        _slot.Changed += OnCardChanged;
    }

    /// <summary>Raised after the power or the card changes, and when the power-on checks give their result.</summary>
    public event Action? Changed;

    /// <summary>Raised once per switch-on, when the start-up delay is over and the power-on checks have run, with their result.</summary>
    public event Action<PostResult>? Checked;

    /// <summary>The parts of the machine, exactly the ones this change names.</summary>
    public static IReadOnlyList<MachinePart> Parts { get; } = Enum.GetValues<MachinePart>();

    /// <summary>The chassis, with the cover and every screw.</summary>
    public Chassis Chassis { get; }

    /// <summary>The name of the ISA connector the machine's card goes on.</summary>
    public string CardConnector { get; }

    /// <summary>The card on <paramref name="connector"/>, or null when it is empty. A connector the machine does not have is a programming error.</summary>
    public Card? CardIn(string connector) =>
        connector == CardConnector ? _slot.Card : throw new ArgumentException($"the machine has no connector '{connector}'", nameof(connector));

    /// <summary>True while the power is on.</summary>
    public bool IsPoweredOn { get; private set; }

    /// <summary>True from switch-on until the power-on checks have run: the power is on, but there is no result yet.</summary>
    public bool IsStartingUp => IsPoweredOn && !_checksDone;

    /// <summary>How long the machine takes from switch-on to its power-on checks, in seconds.</summary>
    public double StartUpSeconds { get; }

    /// <summary>The power supply with the machine's fan.</summary>
    public PowerSupply PowerSupply { get; }

    /// <summary>The drives, in the order the machine looks for one to start from; at least one.</summary>
    public IReadOnlyList<HardDisk> Drives { get; }

    /// <summary>True while the monitor has a picture: set to POST's result when the power-on checks run, and cleared at power-off. Changes to the card while it runs leave it as it was.</summary>
    public bool HasPicture { get; private set; }

    /// <summary>
    /// True once the machine has booted with the card as it is now; pulling or fitting a card clears it, doing up or undoing its screw does not (R10). Only the power-on checks
    /// set it, never the switch-on itself, so an earlier boot still counts during a later start-up delay.
    /// </summary>
    public bool BootedSinceChange { get; private set; }

    /// <summary>
    /// True once the monitor has had a picture with the card as it is now; pulling or fitting a card clears it, its screw does not. Like
    /// <see cref="BootedSinceChange"/> it is set only by the power-on checks and kept when the power goes off, so it is not <see cref="HasPicture"/>.
    /// </summary>
    public bool ShowedPictureSinceChange { get; private set; }

    /// <summary>What POST makes of the machine as it is now: the power-on checks, run in order over its parts.</summary>
    public PostResult Post() => PowerOnChecks.Run(AnswerAt, Drives);

    /// <summary>How the machine answers the checks at <paramref name="stage"/>: the card answers the video stage. Nothing breaks the power supply, the CPU, the memory or the drives yet, so they always pass.</summary>
    public StageAnswer AnswerAt(PostStage stage) => stage switch
    {
        PostStage.Power or PostStage.Cpu or PostStage.Memory or PostStage.Drives => StageAnswer.Healthy,
        PostStage.Video => _slot.Answer(),
        _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "a stage the machine does not know"),
    };

    /// <summary>Switches on (cover on or off, R4): the machine starts up, and its checks run when <see cref="Advance"/> has counted the start-up delay. Already on: nothing changes.</summary>
    public void PowerOn()
    {
        if (IsPoweredOn)
        {
            return;
        }

        IsPoweredOn = true;
        _startedUpSeconds = 0;
        _checksDone = false;
        Changed?.Invoke();
    }

    /// <summary>What a click on the power switch does: switches on when it is off, off when it is on.</summary>
    public void TogglePower()
    {
        if (IsPoweredOn)
        {
            PowerOff();
        }
        else
        {
            PowerOn();
        }
    }

    /// <summary>
    /// What a press on the power switch with <paramref name="tool"/> in hand does: the same as <see cref="TogglePower"/> when the tool works on the switch
    /// (every tool does), else nothing.
    /// </summary>
    public void PressSwitch(Tool tool)
    {
        if (ToolUse.Acts(tool, ThingKind.PowerSwitch))
        {
            TogglePower();
        }
    }

    /// <summary>
    /// Lets <paramref name="seconds"/> of play time pass. While the machine is starting up they count towards the start-up delay, and when it is
    /// reached the power-on checks run once: the monitor gets its picture or not, <see cref="BootedSinceChange"/> and <see cref="ShowedPictureSinceChange"/> are set by what the checks found, and
    /// <see cref="Checked"/> is raised with the result. Otherwise nothing happens. The card is judged at that moment. A negative or non-finite time is a programming error.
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

    /// <summary>Switches off, dropping a start-up delay that was under way. Whether it booted since the last change is kept.</summary>
    public void PowerOff()
    {
        if (!IsPoweredOn)
        {
            return;
        }

        IsPoweredOn = false;
        HasPicture = false;
        _startedUpSeconds = 0;
        _checksDone = false;
        Changed?.Invoke();
    }

    /// <summary>How many bracket screws the machine has: one, for its one ISA slot.</summary>
    public const int BracketScrews = 1;

    /// <summary>
    /// Pulls the card out. Refuses, nothing changing, with the cover on, with the power on, with the slot empty, or with the screw still in,
    /// checked in that order; <paramref name="card"/> is the card on success, else null.
    /// </summary>
    public Refusal? TryPull(out Card? card)
    {
        card = null;
        if (Chassis.Reach() is { } outOfReach)
        {
            return outOfReach;
        }

        if (IsPoweredOn)
        {
            return Refusal.PowerMustBeOff;
        }

        if (_slot.Card is not null && Chassis.Secure(CardConnector) is null)
        {
            return Refusal.BracketScrewIn;
        }

        return _slot.TryRemove(out card);
    }

    /// <summary>Seats a card in the slot (still to be screwed). Refuses with the cover on, with the power on, or with the slot taken, checked in that order.</summary>
    public Refusal? TryFit(Card card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return Chassis.Reach() ?? (IsPoweredOn ? Refusal.PowerMustBeOff : _slot.TrySeat(card));
    }

    private void OnCardChanged()
    {
        BootedSinceChange = false;
        ShowedPictureSinceChange = false;
        Changed?.Invoke();
    }
}
