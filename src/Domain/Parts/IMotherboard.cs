using System.Collections.Generic;
using PcShop.Domain.Bios;

namespace PcShop.Domain.Parts;

/// <summary>
/// The motherboard as the rules see it (change 0032): it owns its sockets and ISA connectors, knows which card is on which, and answers POST once it has power.
/// A part takes its power from whatever supplies it and never asks the machine.
/// </summary>
public interface IMotherboard
{
    /// <summary>The names of the board's ISA connectors, in the order of its part data.</summary>
    IReadOnlyList<string> IsaConnectors { get; }

    /// <summary>The names of the board's other sockets (the CPU's and the memory's), in the order of its part data.</summary>
    IReadOnlyList<string> Sockets { get; }

    /// <summary>The id of the part in the socket <paramref name="socket"/>, or null when it is empty. A socket the board does not have is a programming error.</summary>
    string? PartIn(string socket);

    /// <summary>The card on <paramref name="connector"/>, or null when it is empty. A connector the board does not have is a programming error.</summary>
    IIsaCard? CardIn(string connector);

    /// <summary>The power rails the board is fed with (<c>+5V</c>), which it passes to its slots: those the live P8 and P9 carry. A board with no power connectors has every rail.</summary>
    IReadOnlyList<string> Rails { get; }

    /// <summary>True when the board feeds <paramref name="card"/> with every rail the card draws.</summary>
    bool Feeds(IIsaCard card);

    /// <summary>True while the board has power: the chassis it is in supplies it. Worked out when asked.</summary>
    bool HasPower { get; }

    /// <summary>How the board answers POST at <paramref name="stage"/>: what its cards say, and for a stage no card answers, healthy, except that without a card to give a picture the video stage is dead.</summary>
    StageAnswer AnswerAt(PostStage stage);
}
