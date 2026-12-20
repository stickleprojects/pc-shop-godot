using System;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;

namespace PcShop.Core.Parts;

/// <summary>
/// The name the player sees when the mouse is over a part (Kieron, 17 Dec 2026): it comes from the part's own data (<see cref="Part.Name"/>, the <c>name</c> in its <c>part.json</c>),
/// and not from the label the part's model carries. The model only says where the name goes: its own node is labelled, and that label is replaced by the part's name.
/// </summary>
public static class HoverName
{
    /// <summary>
    /// The name to show for <paramref name="part"/>, or the error that names the part. A part whose model has no label of its own cannot show its name, so that is an error;
    /// a case is the exception, because it is not hovered as one piece (its labelled bits, the power switch and the vents, are) and its model keeps its own labels: null, nothing to replace.
    /// </summary>
    /// <param name="part">The part, whose data holds the name.</param>
    /// <param name="modelIsLabelled">True when the node of the part's own model carries a label.</param>
    public static ModelDataResult<string?> For(Part part, bool modelIsLabelled)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (part.Kind == CaseModel.KindId)
        {
            return ModelDataResult<string?>.Ok(null);
        }

        if (string.IsNullOrWhiteSpace(part.Name))
        {
            return ModelDataResult<string?>.Fail($"{part.Id}: the part has no name to show when the mouse is over it");
        }

        return modelIsLabelled
            ? ModelDataResult<string?>.Ok(part.Name)
            : ModelDataResult<string?>.Fail($"{part.Id}: its model has no label on its own node, so its name '{part.Name}' has nowhere to go");
    }
}
