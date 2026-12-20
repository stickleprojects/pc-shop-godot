using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>A floppy drive. The start-up text lists it by what its disk holds. Each is a part of its own (change 0036): it has a hidden id.</summary>
/// <param name="Kilobytes">How much a disk in it holds.</param>
public sealed record FloppyDrive(int Kilobytes) : IPart
{
    /// <summary>The kind of part that is a floppy drive, as the part's data names it.</summary>
    public const string KindId = PartKinds.FloppyKindId;

    /// <summary>The model of the floppy drive the game ships.</summary>
    public const string ModelOfShipped = "base/floppy-drive/fd35";

    /// <inheritdoc/>
    public required UnitId Unit { get; init; }

    /// <inheritdoc/>
    public string ModelId { get; init; } = ModelOfShipped;

    /// <inheritdoc/>
    public string? Fits { get; init; } = HardDisk.SmallDriveFits;
}
