using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>
/// What a motherboard has, read once from the job's board and kept: its ISA connectors, the card on each at the start, and its other sockets with the id of the part in each.
/// It holds no state that changes, so the job keeps one and every board built from it starts the same.
/// </summary>
public sealed class BoardLayout
{
    /// <summary>A layout with the connectors <paramref name="isaConnectors"/>, the cards <paramref name="cards"/> on some of them, the sockets <paramref name="sockets"/> (a socket's name, and the id of the part in it or null) and the power connectors <paramref name="connectors"/>.</summary>
    public BoardLayout(IReadOnlyList<string> isaConnectors, IReadOnlyDictionary<string, IIsaCard> cards, IReadOnlyDictionary<string, string?> sockets, IReadOnlyList<ConnectorSpec>? connectors = null)
    {
        ArgumentNullException.ThrowIfNull(isaConnectors);
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(sockets);
        if (isaConnectors.Distinct().Count() != isaConnectors.Count)
        {
            throw new ArgumentException("a connector is named twice", nameof(isaConnectors));
        }

        if (cards.Keys.FirstOrDefault(connector => !isaConnectors.Contains(connector)) is { } unknown)
        {
            throw new ArgumentException($"the board has no connector '{unknown}' for its card", nameof(cards));
        }

        IsaConnectors = [.. isaConnectors];
        Cards = new Dictionary<string, IIsaCard>(cards, StringComparer.Ordinal);
        Sockets = new Dictionary<string, string?>(sockets, StringComparer.Ordinal);
        SocketNames = [.. sockets.Keys];
        Connectors = connectors ?? [];
    }

    /// <summary>The names of the ISA connectors, in the order of the board's part data.</summary>
    public IReadOnlyList<string> IsaConnectors { get; }

    /// <summary>The card on each connector that has one at the start, by connector.</summary>
    public IReadOnlyDictionary<string, IIsaCard> Cards { get; }

    /// <summary>The id of the part in each other socket, or null when it is empty, by socket.</summary>
    public IReadOnlyDictionary<string, string?> Sockets { get; }

    /// <summary>The board's power connectors (P8 and P9 on the shipped board), as its part's data gives them; none for a board that has none.</summary>
    public IReadOnlyList<ConnectorSpec> Connectors { get; }

    /// <summary>The names of the other sockets, in the order of the board's part data.</summary>
    public IReadOnlyList<string> SocketNames { get; }

    /// <summary>The layout of the job's board <paramref name="board"/> with the parts fitted in it, each card with a new id from <paramref name="ids"/>: its ISA connectors (the slots that take a card), the card in each, and its other sockets with their parts.</summary>
    /// <exception cref="InvalidOperationException">A part sits on a connector and is not a card the game knows.</exception>
    public static BoardLayout From(FittedPart board, UnitIds ids)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(ids);
        var fittedIn = new Dictionary<string, FittedPart>(StringComparer.Ordinal);
        foreach (var fitted in board.Parts)
        {
            fittedIn[fitted.Slot] = fitted;
        }

        var connectors = new List<string>();
        var cards = new Dictionary<string, IIsaCard>();
        var sockets = new Dictionary<string, string?>();
        foreach (var slot in board.Part.Slots)
        {
            fittedIn.TryGetValue(slot.Point, out var held);
            if (slot.Takes != Motherboard.IsaTakes)
            {
                sockets[slot.Point] = held?.Part.Id;
                continue;
            }

            connectors.Add(slot.Point);
            if (held is not null)
            {
                cards.Add(slot.Point, CardKinds.IsaCardFrom(held, ids) ?? throw new InvalidOperationException($"{held.Part.Id} is not a card the game knows"));
            }
        }

        return new BoardLayout(connectors, cards, sockets, board.Part.Connectors);
    }
}
