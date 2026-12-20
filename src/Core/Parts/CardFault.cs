using PcShop.Domain.Bios;

namespace PcShop.Core.Parts;

/// <summary>
/// A way a card can be faulty. The card applies its faults to its healthy answer; the machine, the checks and the job
/// never see a fault, only how the card answers, so a new fault is a new subclass and nothing else.
/// </summary>
public abstract class CardFault
{
    /// <summary>True when the card shows the fault: the scorch mark on a burnt card.</summary>
    public virtual bool LooksBurnt => false;

    /// <summary>What the card answers with this fault, given what it would answer without it.</summary>
    public abstract StageAnswer Apply(StageAnswer healthy);
}
