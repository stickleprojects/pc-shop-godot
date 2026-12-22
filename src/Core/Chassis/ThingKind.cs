using System;
using System.Collections.Generic;

namespace PcShop.Core.Chassis;

/// <summary>
/// A kind of thing on the bench that a tool can be used on. Each kind declares, beside its own definition below, the set of tools that work on
/// it (<see cref="AcceptedTools"/>): a set, so several tools can work on one part, and a part's tools are never decided by a switch or an if
/// chain somewhere else (Kieron, 15 Dec 2026). Adding a tool or a kind touches only the kind's own line. <see cref="ToolUse"/> only looks a tool up.
/// </summary>
public sealed class ThingKind
{
    /// <summary>A screw in the case or in a card's bracket.</summary>
    public static readonly ThingKind Screw = new(nameof(Screw), Tool.Screwdriver);

    /// <summary>The empty hole a screw came out of.</summary>
    public static readonly ThingKind ScrewHole = new(nameof(ScrewHole), Tool.Screwdriver);

    /// <summary>The case's cover, moved by hand.</summary>
    public static readonly ThingKind Cover = new(nameof(Cover), Tool.Hand);

    /// <summary>A card, in the slot, on the rest place or in the box, moved by hand.</summary>
    public static readonly ThingKind Card = new(nameof(Card), Tool.Hand);

    /// <summary>The power switch: the hand and the screwdriver work on it; the Cable tool acts on cables only (Kieron, 21 Dec 2026).</summary>
    public static readonly ThingKind PowerSwitch = new(nameof(PowerSwitch), [Tool.Hand, Tool.Screwdriver]);

    /// <summary>The mains cable, coiled on the bench or plugged in at the back, pulled and plugged by hand.</summary>
    public static readonly ThingKind MainsCable = new(nameof(MainsCable), Tool.Hand);

    /// <summary>A cable (change 0038): a click on it with the Cable tool removes it. Only that tool works on it, and it is never taken into the hand view.</summary>
    public static readonly ThingKind Cable = new(nameof(Cable), Tool.Cable);

    /// <summary>The bin, a card is dropped on by hand.</summary>
    public static readonly ThingKind Bin = new(nameof(Bin), Tool.Hand);

    /// <summary>The parts box, a card is dropped on by hand.</summary>
    public static readonly ThingKind PartsBox = new(nameof(PartsBox), Tool.Hand);

    /// <summary>A labelled part that is only looked at (the drive bays, vents, buttons, badge, ISA slot, monitor).</summary>
    public static readonly ThingKind Dressing = new(nameof(Dressing), Tool.Hand);

    private ThingKind(string name, params Tool[] tools)
    {
        Name = name;
        AcceptedTools = new HashSet<Tool>(tools);
    }

    /// <summary>Every kind there is.</summary>
    public static IReadOnlyList<ThingKind> All { get; } = new[] { Screw, ScrewHole, Cover, Card, PowerSwitch, MainsCable, Cable, Bin, PartsBox, Dressing };

    /// <summary>The kind's name, for messages.</summary>
    public string Name { get; }

    /// <summary>The tools that work on this kind of thing.</summary>
    public IReadOnlySet<Tool> AcceptedTools { get; }

    /// <inheritdoc />
    public override string ToString() => Name;
}
