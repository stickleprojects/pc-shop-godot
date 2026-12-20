using PcShop.Domain.Bios;

namespace PcShop.Domain.Parts;

/// <summary>
/// A card that goes on an ISA connector (change 0032; ADR 0004: one interface for the connection). The motherboard holds it and asks it what it makes of each
/// stage of POST, and never what kind of card it is.
/// </summary>
public interface IIsaCard : IPart
{
    /// <summary>True when a fault shows on the card itself: it is drawn scorched.</summary>
    bool LooksBurnt { get; }

    /// <summary>How the card answers POST at <paramref name="stage"/>; null when the card takes no part in that stage.</summary>
    StageAnswer? AnswerAt(PostStage stage);
}
