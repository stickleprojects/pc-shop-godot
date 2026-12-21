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

    /// <summary>Gives the chassis the bracket screw, in, of the card at <paramref name="connector"/>; a connector has one.</summary>
    public ScrewState AddBracketScrew(string connector)
    {
        ArgumentException.ThrowIfNullOrEmpty(connector);
        var screw = NewScrew();
        return _bracketScrews.TryAdd(connector, screw) ? screw : throw new ArgumentException($"'{connector}' already has a bracket screw", nameof(connector));
    }

    /// <summary>The bracket screw of the card at <paramref name="connector"/>.</summary>
    public ScrewState BracketScrew(string connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        return _bracketScrews.TryGetValue(connector, out var screw) ? screw : throw new ArgumentException($"'{connector}' has no bracket screw", nameof(connector));
    }

    /// <inheritdoc/>
    public Refusal? Reach() => Cover.IsOff ? null : Refusal.CoverMustBeOff;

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
