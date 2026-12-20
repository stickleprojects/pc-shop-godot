namespace PcShop.Core.Parts;

/// <summary>A floppy drive. The start-up text lists it by what its disk holds.</summary>
/// <param name="Kilobytes">How much a disk in it holds.</param>
public sealed record FloppyDrive(int Kilobytes)
{
    /// <summary>The kind of part that is a floppy drive, as the part's data names it.</summary>
    public const string KindId = PartKinds.FloppyKindId;
}
