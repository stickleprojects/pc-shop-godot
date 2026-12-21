using System;
using System.Collections.Generic;
using Godot;
using PcShop.Domain.Parts;

namespace PcShop.Controller;

/// <summary>
/// How the player turned each part in the hand view (change 0036, R8), kept by the part's hidden id. The turn is the part's, so it stays while the part is carried or in the box, and a part never turned has none.
/// A part fitted in a slot is always drawn as that slot draws it: the turn is not applied there (playtest, 21 Dec: a card came back across its slot). It is a view of the player's choice and records nothing of where the part is.
/// </summary>
public sealed class PartTurns
{
    private readonly Dictionary<UnitId, Basis> _turns = new();

    /// <summary>The turn kept for the part with the id <paramref name="unit"/>, or null when it was never turned.</summary>
    public Basis? Of(UnitId unit) => _turns.TryGetValue(unit, out var turn) ? turn : null;

    /// <summary>Keeps <paramref name="turn"/> as the part's turn, in place of any earlier one.</summary>
    public void Keep(UnitId unit, Basis turn) => _turns[unit] = turn.Orthonormalized();
}
