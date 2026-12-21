using System;
using System.Collections.Generic;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>
/// A floppy drive. The start-up text lists it by what its disk holds. Each is a part of its own (change 0036): it has a hidden id. It owns its connectors (change 0038) and is found while they are plugged in. A drive is what its disk
/// holds: two drives of one size are equal, whatever is plugged in.
/// </summary>
/// <param name="Kilobytes">How much a disk in it holds.</param>
/// <param name="Specs">The connectors the drive's part has; none for a drive that has none.</param>
public sealed record FloppyDrive(int Kilobytes, IReadOnlyList<ConnectorSpec>? Specs = null) : IPart, IConnectorOwner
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

    /// <inheritdoc/>
    public IReadOnlyList<Connector> Connectors { get; } = ConnectorSpec.MakeAll(Specs);

    /// <summary>True when the machine finds the drive at start-up: every connector it has is live.</summary>
    public bool IsFound => ((IConnectorOwner)this).IsPluggedIn;

    /// <summary>The same drive (same id, model and fit) with connectors of its own, all empty: each machine has its own.</summary>
    public FloppyDrive Fresh() => new(Kilobytes, Specs) { Unit = Unit, ModelId = ModelId, Fits = Fits };

    /// <summary>A drive is its part: its id, model, fit and size; what is plugged in is not part of it.</summary>
    public bool Equals(FloppyDrive? other) => other is not null && Kilobytes == other.Kilobytes && Unit.Equals(other.Unit) && ModelId == other.ModelId && Fits == other.Fits;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Kilobytes, Unit, ModelId, Fits);
}
