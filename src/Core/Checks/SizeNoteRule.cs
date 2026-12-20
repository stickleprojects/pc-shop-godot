using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>
/// A part larger than the standard size for its slot's type that still fits: a note and never a problem (R10), because the standard sizes are about the room a
/// case leaves, and a part may be bigger when the room beside it is free (a double-length graphics card in a roomy case). A part too big for the opening is
/// <see cref="OpeningRule"/>'s error and is not noted here.
/// </summary>
public sealed class SizeNoteRule : IMachineRule
{
    /// <summary>The kind of a finding of this rule.</summary>
    public const string Kind = "larger-than-standard";

    // The models hold their sizes as 32-bit floats; see OpeningRule.
    private const double ModelRounding = 0.00001;

    /// <inheritdoc />
    public bool Applies(FittedPart part) => true;

    /// <inheritdoc />
    public IEnumerable<MachineProblem> Problems(FittedPart part, MachineConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(conditions);

        // A part with no model is OpeningRule's error: there is no size to compare.
        if (conditions.SlotTakes(part) is not { } takes || conditions.Rules.SlotType(takes) is not { } type || conditions.ModelOf(part.Part) is not { } model)
        {
            return [];
        }

        var larger = type.Standard
            .Where(standard => !ExceedsOpening(type, model, standard.Key) && Measurements.Of(model.Size, standard.Key) > standard.Value + ModelRounding)
            .Select(standard => $"its {type.Label(standard.Key)} is {MachineText.Metres(Measurements.Of(model.Size, standard.Key))} against {MachineText.Metres(standard.Value)}")
            .ToList();
        return larger.Count == 0
            ? []
            : [new MachineProblem(conditions.NameOf(part), Kind, $"is larger than the standard size for a '{takes}' slot: {string.Join(", ", larger)}", Severity.Note)];
    }

    private static bool ExceedsOpening(SlotTypeRules type, GlbBounds model, string measurement) =>
        type.Opening.TryGetValue(measurement, out var allowed) && Measurements.Of(model.Size, measurement) > allowed + ModelRounding;
}
