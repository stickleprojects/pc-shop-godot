using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>
/// What a part is told when it is asked for its problems: the rules' data, the model of each part, the rules to apply, and the part it is fitted in. Passed down
/// the tree as it is asked, and never stored on a part, so fitting something else and asking again gives a new answer.
/// </summary>
/// <param name="Rules">The numbers the checks work from (<c>data/machine_rules.json</c>).</param>
/// <param name="Models">Gives the model's bounds of the part with an id, or null when it has no model; the caller reads the <c>.glb</c> files.</param>
/// <param name="Checks">The rules the machine is checked by.</param>
/// <param name="Holder">The part the one being asked is fitted in; null for the case, the root.</param>
public sealed record MachineConditions(MachineRules Rules, Func<string, GlbBounds?> Models, IReadOnlyList<IMachineRule> Checks, FittedPart? Holder = null)
{
    /// <summary>The conditions with the rules of the size check: whether a part goes in its slot, the notes for a part larger than standard, the layout of a part's slots, parts that run into each other, the notes about room, the power drawn against the power supply's, and each part's figures against the typical <paramref name="ranges"/>.</summary>
    public static MachineConditions Standard(MachineRules rules, Func<string, GlbBounds?> models, TypicalPower ranges) =>
        new(rules, models, [new OpeningRule(), new SizeNoteRule(), new SlotLayoutRule(), new CollisionRule(), new RoomNoteRule(), new PowerRule(), new TypicalPowerRule(ranges)]);

    /// <summary>The conditions with only the rules that can be asked of a part on its own, with nothing fitted and in nothing: the others need a machine or a holder.</summary>
    public static MachineConditions PerPart(MachineRules rules, Func<string, GlbBounds?> models, TypicalPower ranges) =>
        new(rules, models, [new OpeningRule(), new SlotLayoutRule(), new TypicalPowerRule(ranges)]);

    /// <summary>The same conditions with one more rule to check by.</summary>
    public MachineConditions With(IMachineRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return this with { Checks = [.. Checks, rule] };
    }

    /// <summary>The model of <paramref name="part"/> itself: its model without its pieces, which are boxes of their own (R6); null when it has no model.</summary>
    public GlbBounds? ModelOf(Part part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return Models(part.Id)?.Without(part.PieceNodes);
    }

    /// <summary>The conditions for the parts fitted in <paramref name="holder"/>.</summary>
    public MachineConditions Within(FittedPart holder) => this with { Holder = holder };

    /// <summary>The part's name in a problem: its id, and where it is fitted when it is fitted in a part (<c>base/hard-disk/hd40 (in slot.bay_525_upper of base/case/at-desktop)</c>).</summary>
    public string NameOf(FittedPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return Holder is null ? part.Part.Id : $"{part.Part.Id} (in {part.Slot} of {Holder.Part.Id})";
    }

    /// <summary>The kind of slot the part is fitted in (<c>drive-5.25</c>), asked of the holder's own slots; null for the root, or when the holder has no such slot.</summary>
    public string? SlotTakes(FittedPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return Holder?.Part.Slots.FirstOrDefault(slot => slot.Point == part.Slot)?.Takes;
    }
}
