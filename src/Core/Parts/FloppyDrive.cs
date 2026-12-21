using System.Collections.Generic;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;

namespace PcShop.Core.Parts;

/// <summary>
/// A floppy drive. The start-up text lists it by what its disk holds. It owns its connectors (change 0038) and is found while they are plugged in. A drive is what its disk
/// holds: two drives of one size are equal, whatever is plugged in.
/// </summary>
/// <param name="Kilobytes">How much a disk in it holds.</param>
/// <param name="Specs">The connectors the drive's part has; none for a drive that has none.</param>
public sealed record FloppyDrive(int Kilobytes, IReadOnlyList<ConnectorSpec>? Specs = null) : IConnectorOwner
{
    /// <summary>The kind of part that is a floppy drive, as the part's data names it.</summary>
    public const string KindId = PartKinds.FloppyKindId;

    /// <inheritdoc/>
    public IReadOnlyList<Connector> Connectors { get; } = ConnectorSpec.MakeAll(Specs);

    /// <summary>True when the machine finds the drive at start-up: every connector it has is live.</summary>
    public bool IsFound => ((IConnectorOwner)this).IsPluggedIn;

    /// <summary>A drive like this one with its own connectors, all empty: each machine has its own.</summary>
    public FloppyDrive Fresh() => new(Kilobytes, Specs);

    /// <inheritdoc/>
    public bool Equals(FloppyDrive? other) => other is not null && Kilobytes == other.Kilobytes;

    /// <inheritdoc/>
    public override int GetHashCode() => Kilobytes;
}
