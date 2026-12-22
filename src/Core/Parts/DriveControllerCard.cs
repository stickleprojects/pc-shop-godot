using System.Collections.Generic;
using PcShop.Core.Cables;
using PcShop.Domain.Bios;
using PcShop.Domain.Cables;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>
/// A drive controller card. It takes no part in POST yet, so it answers no stage; nothing can be wrong with it yet, so it never looks burnt. It owns the ribbon headers
/// (change 0038): the drives' ribbons plug in them. A card is its part: its id, model and fit; what is plugged in is not part of it.
/// </summary>
/// <param name="Specs">The connectors the card's part has; none for a card that has none.</param>
/// <param name="Draws">The power rails the card draws from the board; none for a card that draws none.</param>
public sealed record DriveControllerCard(IReadOnlyList<ConnectorSpec>? Specs = null, IReadOnlyList<string>? Draws = null) : IIsaCard, IConnectorOwner
{
    /// <summary>The kind of part that is a drive controller card, as the part ids name it (<c>base/drive-controller/dc16</c>).</summary>
    public const string KindId = "drive-controller";

    /// <summary>The model of the drive controller card the game ships.</summary>
    public const string ModelOfShipped = "base/drive-controller/dc16";

    /// <inheritdoc/>
    public required UnitId Unit { get; init; }

    /// <inheritdoc/>
    public string ModelId { get; init; } = ModelOfShipped;

    /// <inheritdoc/>
    public string? Fits { get; init; } = Motherboard.IsaTakes;

    /// <inheritdoc/>
    public IReadOnlyList<Connector> Connectors { get; } = ConnectorSpec.MakeAll(Specs);

    /// <inheritdoc/>
    public IReadOnlyList<string> Rails => Draws ?? [];

    /// <inheritdoc/>
    public bool LooksBurnt => false;

    /// <inheritdoc/>
    public StageAnswer? AnswerAt(PostStage stage) => null;

    /// <inheritdoc/>
    public IIsaCard Fresh() => new DriveControllerCard(Specs, Draws) { Unit = Unit, ModelId = ModelId, Fits = Fits };

    /// <inheritdoc/>
    public bool Equals(DriveControllerCard? other) => other is not null && Unit.Equals(other.Unit) && ModelId == other.ModelId && Fits == other.Fits;

    /// <inheritdoc/>
    public override int GetHashCode() => System.HashCode.Combine(Unit, ModelId, Fits);
}
