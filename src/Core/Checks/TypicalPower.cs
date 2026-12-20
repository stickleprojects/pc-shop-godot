using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>Which way a power figure goes.</summary>
public enum PowerDirection
{
    /// <summary>The part takes current from the rail.</summary>
    Draws,

    /// <summary>The part gives current on the rail.</summary>
    Supplies,
}

/// <summary>What a typical range is recorded for.</summary>
/// <param name="Kind">The kind of part (<c>hard-disk</c>).</param>
/// <param name="Direction">Whether the figure is drawn or supplied.</param>
/// <param name="Rail">The rail (<c>+5V</c>).</param>
public sealed record PowerRangeKey(string Kind, PowerDirection Direction, string Rail);

/// <summary>The current typical of the period, in amperes, with the source of the range.</summary>
/// <param name="Min">The lowest believable figure.</param>
/// <param name="Max">The highest believable figure.</param>
/// <param name="Source">Where the range comes from.</param>
public sealed record PowerRange(double Min, double Max, string Source);

/// <summary>Why a figure has no range to be judged against: the first of kind, direction and rail that none is recorded for.</summary>
public enum MissingRange
{
    /// <summary>No range is recorded for the kind of part at all.</summary>
    Kind,

    /// <summary>The kind has ranges, but none for this direction.</summary>
    Direction,

    /// <summary>The kind and direction have ranges, but none for this rail.</summary>
    Rail,
}

/// <summary>A figure of a part that is not believable: outside its range, or with no range recorded for it.</summary>
/// <param name="Part">The part's id.</param>
/// <param name="Direction">Whether the figure is drawn or supplied.</param>
/// <param name="Rail">The rail.</param>
/// <param name="Amps">The part's figure.</param>
/// <param name="Range">The range it is outside; null when none is recorded.</param>
/// <param name="Missing">What has no range; null when the figure is outside one.</param>
public sealed record PowerOutlier(string Part, PowerDirection Direction, string Rail, double Amps, PowerRange? Range, MissingRange? Missing);

/// <summary>
/// The typical ranges of the parts' power figures, and the rule that judges a part against them (change 0034). It reads only what it is given, so any caller
/// can ask it. It states what a believable part is, and is no power model (<c>docs/pc-architecture.md</c>, *Power and start-up*).
/// </summary>
public sealed class TypicalPower
{
    /// <summary>The ranges <paramref name="ranges"/>, by kind, direction and rail.</summary>
    public TypicalPower(IReadOnlyDictionary<PowerRangeKey, PowerRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(ranges);
        Ranges = ranges;
    }

    /// <summary>The recorded ranges.</summary>
    public IReadOnlyDictionary<PowerRangeKey, PowerRange> Ranges { get; }

    /// <summary>The figures of <paramref name="part"/> that are outside their range or have none, the draws first, each direction by rail.</summary>
    public IEnumerable<PowerOutlier> Outside(Part part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return Judge(part, PowerDirection.Draws, part.Power?.Draws).Concat(Judge(part, PowerDirection.Supplies, part.Power?.Supplies)).ToList();
    }

    // The outliers among the figures of one direction.
    private IEnumerable<PowerOutlier> Judge(Part part, PowerDirection direction, IReadOnlyDictionary<string, PowerFigure>? figures)
    {
        foreach (var rail in PartPower.Rails)
        {
            if (figures is null || !figures.TryGetValue(rail, out var figure))
            {
                continue;
            }

            if (!Ranges.TryGetValue(new PowerRangeKey(part.Kind, direction, rail), out var range))
            {
                yield return new PowerOutlier(part.Id, direction, rail, figure.Amps, null, WhatIsMissing(part.Kind, direction));
            }
            else if (figure.Amps < range.Min || figure.Amps > range.Max)
            {
                yield return new PowerOutlier(part.Id, direction, rail, figure.Amps, range, null);
            }
        }
    }

    private MissingRange WhatIsMissing(string kind, PowerDirection direction)
    {
        if (!Ranges.Keys.Any(key => key.Kind == kind))
        {
            return MissingRange.Kind;
        }

        return Ranges.Keys.Any(key => key.Kind == kind && key.Direction == direction) ? MissingRange.Rail : MissingRange.Direction;
    }
}
