using System.Collections.Generic;
using PcShop.Domain.Bios;

namespace PcShop.Domain.Parts;

/// <summary>
/// A card that goes on an ISA connector (change 0032; ADR 0004: one interface for the connection). The motherboard holds it and asks it what it makes of each
/// stage of POST, and never what kind of card it is.
/// </summary>
public interface IIsaCard : IPart
{
    /// <summary>The power rails the card draws from the board (<c>+5V</c>): a board that is not fed with one of them starves the card (change 0038). None for a card that draws none.</summary>
    IReadOnlyList<string> Rails { get; }

    /// <summary>A card like this one for another machine: a card that owns connectors has its own, all empty; one that owns none can be shared.</summary>
    IIsaCard Fresh();

    /// <summary>True when a fault shows on the card itself: it is drawn scorched.</summary>
    bool LooksBurnt { get; }

    /// <summary>How the card answers POST at <paramref name="stage"/>; null when the card takes no part in that stage.</summary>
    StageAnswer? AnswerAt(PostStage stage);
}
