using PcShop.Domain.Bios;

namespace PcShop.Core.Parts;

/// <summary>A dead card: it gives no answer at all and shows a scorch mark. The one card fault of the first job.</summary>
public sealed class DeadCardFault : CardFault
{
    /// <summary>The id of this fault in the data.</summary>
    public const string Id = "dead-card";

    /// <inheritdoc />
    public override bool LooksBurnt => true;

    /// <inheritdoc />
    public override StageAnswer Apply(StageAnswer healthy) => StageAnswer.Dead;
}
