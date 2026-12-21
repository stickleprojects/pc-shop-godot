using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;

namespace PcShop.Core.Parts;

/// <summary>
/// A hard disk. The start-up text names it by its size, and the machine starts from the first one in its drive list that is found. It owns its connectors (change 0038): it is
/// found while its power lead and its ribbon are plugged in, and is not once either is off (<see cref="IsFound"/>). A disk is its size; two disks of one size are equal, whatever is plugged in.
/// </summary>
/// <param name="Megabytes">How much the disk holds.</param>
/// <param name="Specs">The connectors the disk's part has (<c>connectors</c> in its <c>part.json</c>); none for a disk that has none.</param>
public sealed record HardDisk(int Megabytes, IReadOnlyList<ConnectorSpec>? Specs = null) : IConnectorOwner
{
    /// <summary>The kind of drive that is a hard disk, as the data's drive list names it.</summary>
    public const string KindId = "hard-disk";

    /// <inheritdoc/>
    public IReadOnlyList<Connector> Connectors { get; } = ConnectorSpec.MakeAll(Specs);

    /// <summary>True while the disk's power lead is plugged in (or no cables are in the machine): it spins whatever the board is fed with.</summary>
    public bool IsPowered => Connectors.Where(connector => connector.Kind == ConnectorKinds.DrivePowerMolex).All(connector => connector.IsLive);

    /// <summary>True when the machine finds the disk at start-up: every connector it has is live, its power lead and its ribbon.</summary>
    public bool IsFound => ((IConnectorOwner)this).IsPluggedIn;

    /// <summary>A disk like this one with its own connectors, all empty: each machine has its own.</summary>
    public HardDisk Fresh() => new(Megabytes, Specs);

    /// <inheritdoc/>
    public bool Equals(HardDisk? other) => other is not null && Megabytes == other.Megabytes;

    /// <inheritdoc/>
    public override int GetHashCode() => Megabytes;
}
