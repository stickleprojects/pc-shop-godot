using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;

namespace PcShop.Core.Config;

/// <summary>
/// The saved shape of one part (R1, R2, AC16): its hidden id, its model and its faults, which a serialiser (System.Text.Json) writes and reads back unchanged. It is not a save
/// file, which is M7; it only shows that a part's id and faults can be kept. Where the part is is not in it: that is the chassis's and the box's to say.
/// </summary>
public sealed record PartShape
{
    /// <summary>The part's hidden id, as a number.</summary>
    public int Unit { get; init; }

    /// <summary>The id of the part's model (<c>base/graphics-card/vga16</c>).</summary>
    public string Model { get; init; } = string.Empty;

    /// <summary>The ids of the part's faults, as the data names them (<c>dead-card</c>); none for a working part.</summary>
    public List<string> Faults { get; init; } = [];

    /// <summary>The shape of <paramref name="part"/>.</summary>
    /// <exception cref="ArgumentException">The part is not one the game can save yet.</exception>
    public static PartShape Of(IPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return part switch
        {
            Card card => new PartShape { Unit = card.Unit.Value, Model = card.ModelId, Faults = [.. card.Faults.Select(CardFaults.IdOf)] },
            DriveControllerCard controller => new PartShape { Unit = controller.Unit.Value, Model = controller.ModelId },
            _ => throw new ArgumentException($"{part.ModelId} is not a part the game can save yet", nameof(part)),
        };
    }

    /// <summary>The part this shape is: the same id, the same model and the same faults.</summary>
    /// <exception cref="InvalidOperationException">The model is not one the game knows, or a fault id is not one the game knows.</exception>
    public IPart ToPart()
    {
        var unit = new UnitId(Unit);
        return PartId.KindOf(Model) switch
        {
            CardKinds.GraphicsCardKindId => new Card(CardKind.Vga, [.. Faults.Select(id => CardFaults.FromId(id) ?? throw new InvalidOperationException($"'{id}' is not a fault the game knows"))]) { Unit = unit, ModelId = Model },
            DriveControllerCard.KindId => new DriveControllerCard { Unit = unit, ModelId = Model },
            _ => throw new InvalidOperationException($"{Model} is not a part the game can load yet"),
        };
    }
}
