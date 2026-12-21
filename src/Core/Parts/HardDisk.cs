using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>A hard disk. The start-up text names it by its size, and the machine starts from the first one in its drive list. Each is a part of its own (change 0036): it has a hidden id.</summary>
/// <param name="Megabytes">How much the disk holds.</param>
public sealed record HardDisk(int Megabytes) : IPart
{
    /// <summary>The kind of drive that is a hard disk, as the data's drive list names it.</summary>
    public const string KindId = "hard-disk";

    /// <summary>The model of the hard disk the game ships.</summary>
    public const string ModelOfShipped = "base/hard-disk/hd40";

    /// <summary>The kind of slot a 3.5-inch drive fits.</summary>
    public const string SmallDriveFits = "drive-3.5";

    /// <inheritdoc/>
    public required UnitId Unit { get; init; }

    /// <inheritdoc/>
    public string ModelId { get; init; } = ModelOfShipped;

    /// <inheritdoc/>
    public string? Fits { get; init; } = SmallDriveFits;
}
