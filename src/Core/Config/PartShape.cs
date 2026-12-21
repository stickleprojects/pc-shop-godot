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

    /// <summary>How much a drive holds: a hard disk's megabytes, a floppy drive's kilobytes; 0 for a part that holds nothing.</summary>
    public int Capacity { get; init; }

    /// <summary>The slots of a cage, each a point and the kind of part it takes; none for a part with no slots.</summary>
    public List<SlotShape> Slots { get; init; } = [];

    /// <summary>What a cage holds, each part with the slot it is in; none for a part that holds nothing.</summary>
    public List<HeldShape> Held { get; init; } = [];

    /// <summary>The shape of <paramref name="part"/>.</summary>
    /// <exception cref="ArgumentException">The part is not one the game can save yet.</exception>
    public static PartShape Of(IPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return part switch
        {
            Card card => new PartShape { Unit = card.Unit.Value, Model = card.ModelId, Faults = [.. card.Faults.Select(CardFaults.IdOf)] },
            DriveControllerCard controller => new PartShape { Unit = controller.Unit.Value, Model = controller.ModelId },
            HardDisk disk => new PartShape { Unit = disk.Unit.Value, Model = disk.ModelId, Capacity = disk.Megabytes },
            FloppyDrive floppy => new PartShape { Unit = floppy.Unit.Value, Model = floppy.ModelId, Capacity = floppy.Kilobytes },
            DriveCage cage => new PartShape
            {
                Unit = cage.Unit.Value,
                Model = cage.ModelId,
                Slots = [.. cage.Slots.Select(slot => new SlotShape { Point = slot.Point, Takes = slot.Takes })],
                Held = [.. cage.Slots.Where(slot => cage.In(slot.Point) is not null).Select(slot => new HeldShape { Slot = slot.Point, Part = Of(cage.In(slot.Point)!) })],
            },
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
            HardDisk.KindId => new HardDisk(Capacity) { Unit = unit, ModelId = Model },
            FloppyDrive.KindId => new FloppyDrive(Capacity) { Unit = unit, ModelId = Model },
            DriveCage.KindId => CageOf(unit),
            _ => throw new InvalidOperationException($"{Model} is not a part the game can load yet"),
        };
    }

    private DriveCage CageOf(UnitId unit)
    {
        var cage = new DriveCage(unit, Model, DriveCage.BayFits, [.. Slots.Select(slot => new PartSlot(slot.Point, slot.Takes))]);
        foreach (var held in Held)
        {
            _ = cage.TryHold(held.Slot, held.Part.ToPart()) is null ? 0 : throw new InvalidOperationException($"{Model} has no free slot '{held.Slot}'");
        }

        return cage;
    }
}

/// <summary>A slot of a saved cage: its point and the kind of part it takes.</summary>
public sealed record SlotShape
{
    /// <summary>The slot's point (<c>slot.drive_35</c>).</summary>
    public string Point { get; init; } = string.Empty;

    /// <summary>The kind of part the slot takes (<c>drive-3.5</c>).</summary>
    public string Takes { get; init; } = string.Empty;
}

/// <summary>A part a saved cage holds, with the slot it is in.</summary>
public sealed record HeldShape
{
    /// <summary>The slot's point in the cage.</summary>
    public string Slot { get; init; } = string.Empty;

    /// <summary>The part's own shape.</summary>
    public PartShape Part { get; init; } = new();
}
