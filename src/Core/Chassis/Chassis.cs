using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Chassis;

/// <summary>
/// The chassis (change 0032): the one record of the cover and of every screw. The cover's screws and the bracket screws are the same
/// <see cref="ScrewState"/> objects the screwdriver turns, so what is seen and what the rules judge cannot differ.
/// </summary>
public sealed class Chassis : IChassis
{
    private readonly ScrewState[] _coverScrews;
    private readonly Dictionary<string, ScrewState> _bracketScrews = new(StringComparer.Ordinal);
    private readonly double _holdSeconds;

    /// <summary>
    /// A chassis with its cover on, sliding <paramref name="coverTravel"/> metres to come off, held by <paramref name="coverScrews"/> screws (0 or more), all in;
    /// every screw takes <paramref name="holdSeconds"/> of holding to undo.
    /// </summary>
    public Chassis(double coverTravel, int coverScrews, double holdSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(coverScrews);
        Cover = new CoverState(coverTravel);
        _holdSeconds = holdSeconds;
        _coverScrews = Enumerable.Range(0, coverScrews).Select(_ => new ScrewState(holdSeconds)).ToArray();
    }

    /// <summary>Where the cover is.</summary>
    public CoverState Cover { get; }

    /// <summary>The cover's screws, in the order of the model's screw points.</summary>
    public IReadOnlyList<ScrewState> CoverScrews => _coverScrews;

    /// <summary>Every screw of the chassis: the cover's, then the bracket screws.</summary>
    public IReadOnlyList<ScrewState> Screws => [.. _coverScrews, .. _bracketScrews.Values];

    /// <inheritdoc/>
    public bool CoverLocked => CoverScrewsIn > 0;

    /// <inheritdoc/>
    public bool CoverClosed => Cover.IsClosed;

    /// <inheritdoc/>
    public int CoverScrewsIn => _coverScrews.Count(screw => !screw.IsOut);

    /// <inheritdoc/>
    public int CoverScrewCount => _coverScrews.Length;

    /// <inheritdoc/>
    public bool AllScrewsIn => Screws.All(screw => !screw.IsOut);

    /// <summary>Gives the chassis the bracket screw, in, of the card at <paramref name="connector"/>; a connector has one.</summary>
    public ScrewState AddBracketScrew(string connector)
    {
        ArgumentException.ThrowIfNullOrEmpty(connector);
        var screw = new ScrewState(_holdSeconds);
        return _bracketScrews.TryAdd(connector, screw) ? screw : throw new ArgumentException($"'{connector}' already has a bracket screw", nameof(connector));
    }

    /// <summary>The bracket screw of the card at <paramref name="connector"/>.</summary>
    public ScrewState BracketScrew(string connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        return _bracketScrews.TryGetValue(connector, out var screw) ? screw : throw new ArgumentException($"'{connector}' has no bracket screw", nameof(connector));
    }

    /// <inheritdoc/>
    public Refusal? Reach() => Cover.IsOff ? null : Refusal.CoverMustBeOff;

    /// <inheritdoc/>
    public Refusal? Secure(string connector) => BracketScrew(connector).IsOut ? Refusal.NotScrewedIn : null;

    /// <summary>Drags the cover <paramref name="metres"/> along its rails (positive is back, off the chassis); it does not move while locked.</summary>
    public CoverDragOutcome DragCover(double metres) => Cover.Drag(metres, CoverLocked);
}
