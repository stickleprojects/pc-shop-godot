namespace PcShop.Core.Parts;

/// <summary>A hard disk. The start-up text names it by its size, and the machine starts from the first one in its drive list.</summary>
/// <param name="Megabytes">How much the disk holds.</param>
public sealed record HardDisk(int Megabytes)
{
    /// <summary>The kind of drive that is a hard disk, as the data's drive list names it.</summary>
    public const string KindId = "hard-disk";
}
