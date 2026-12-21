using PcShop.Domain.Bios;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>A drive controller card. It takes no part in POST yet, so it answers no stage; nothing can be wrong with it yet, so it never looks burnt.</summary>
public sealed record DriveControllerCard : IIsaCard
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
    public bool LooksBurnt => false;

    /// <inheritdoc/>
    public StageAnswer? AnswerAt(PostStage stage) => null;
}
