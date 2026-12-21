using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Config;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;

namespace PcShop.Presentation;

/// <summary>The hints a beginner can have (change 0036, R19), each given from its own lowest hint level up.</summary>
public enum HintKind
{
    /// <summary>The slots the held part can go in light up.</summary>
    LightSlots,

    /// <summary>The bin's list puts the parts that fit somewhere now first.</summary>
    SortList,

    /// <summary>The bin's list greys out the parts that fit nowhere yet.</summary>
    GreyList,

    /// <summary>Hovering an empty slot filters the bin's list to the parts that fit it.</summary>
    FilterList,
}

/// <summary>One row of the bin's list as the hints leave it: the row, and whether it is greyed out (the part fits nowhere yet).</summary>
/// <param name="Row">The row.</param>
/// <param name="Greyed">True when the part fits no slot now.</param>
public sealed record HintedRow(BinRow Row, bool Greyed);

/// <summary>
/// What help the player gets at a hint level (change 0036, R19, R20): each hint is given only at or above its own lowest level, level 1 gives none, and a refusal's reason is shown at every level
/// (it is no hint, it is the game saying no). The facts the hints use (which slots a part fits now) are worked out from the chassis, which owns the slots; nothing is recorded here.
/// </summary>
public static class Hints
{
    /// <summary>The lowest level at which the bin's list is sorted and greyed: a little help.</summary>
    public const int SortAndGreyLevel = 4;

    /// <summary>The lowest level at which the held part's slots light up.</summary>
    public const int LightSlotsLevel = 6;

    /// <summary>The lowest level at which hovering an empty slot filters the list: the most help.</summary>
    public const int FilterLevel = 8;

    // the place of a row in the sorted list
    private const int FitsFirst = 0;
    private const int FitsNowhere = 1;
    private const int ScrewsLast = 2;

    /// <summary>The lowest hint level at which <paramref name="kind"/> is given.</summary>
    public static int LowestLevel(HintKind kind) => kind switch
    {
        HintKind.SortList or HintKind.GreyList => SortAndGreyLevel,
        HintKind.LightSlots => LightSlotsLevel,
        HintKind.FilterList => FilterLevel,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>True when <paramref name="kind"/> is given at <paramref name="level"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The level is outside 1 to 10.</exception>
    public static bool IsGiven(HintKind kind, int level) => Checked(level) >= LowestLevel(kind);

    /// <summary>True when a refusal's reason is shown at <paramref name="level"/>: at every level.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The level is outside 1 to 10.</exception>
    public static bool ShowsRefusal(int level) => Checked(level) >= CareerSettings.LowestHintLevel;

    /// <summary>The places <paramref name="part"/> fits now: empty places of its kind, the case's place only for the case on an empty desk, every other place only once the case is on the desk.</summary>
    public static IReadOnlyList<Place> FittingPlaces(IPart part, Chassis chassis)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(chassis);
        return [.. chassis.Places().Where(place => Fits(part, place, chassis))];
    }

    /// <summary>The slots to light up for the part in the hand: the places it fits now when the hint is given at <paramref name="level"/>; none for no part in hand or a level below the hint's.</summary>
    public static IReadOnlyList<Place> SlotsToLight(IPart? held, Chassis chassis, int level)
    {
        ArgumentNullException.ThrowIfNull(chassis);
        return held is null || !IsGiven(HintKind.LightSlots, level) ? [] : FittingPlaces(held, chassis);
    }

    /// <summary>
    /// The bin's rows as the hints at <paramref name="level"/> leave them. The list is sorted (parts that fit somewhere now first, the order otherwise kept, the screws' row last), greyed
    /// (a part that fits nowhere now), and, with <paramref name="hovered"/> an empty place, filtered to the parts that fit it (the screws' row goes); each only at or above its own level.
    /// </summary>
    /// <param name="rows">The bin's rows, as <see cref="BinList.Rows"/> gives them.</param>
    /// <param name="box">The bin, to find each row's part.</param>
    /// <param name="chassis">The machine, which owns the slots.</param>
    /// <param name="hovered">The empty place the pointer is over, or null.</param>
    /// <param name="level">The hint level.</param>
    public static IReadOnlyList<HintedRow> Rows(IReadOnlyList<BinRow> rows, PartsBox box, Chassis chassis, Place? hovered, int level)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(box);
        ArgumentNullException.ThrowIfNull(chassis);
        var sort = IsGiven(HintKind.SortList, level);
        var grey = IsGiven(HintKind.GreyList, level);
        var filter = hovered is not null && IsGiven(HintKind.FilterList, level);
        var kept = new List<(HintedRow Row, bool Fits)>();
        foreach (var row in rows)
        {
            var part = row.Unit is { } unit ? box.Find(unit) : null;
            var fitsNow = part is null || FittingPlaces(part, chassis).Count > 0;
            if (filter && (part is null || !Fits(part, hovered!.Value, chassis)))
            {
                continue;
            }

            kept.Add((new HintedRow(row, grey && !fitsNow), fitsNow));
        }

        // the stable sort keeps the bin's own order among the parts of one kind of answer; the screws' row (no part) is last whatever it says
        return sort ? [.. kept.OrderBy(entry => entry.Row.Row.Unit is null ? ScrewsLast : entry.Fits ? FitsFirst : FitsNowhere).Select(entry => entry.Row)] : [.. kept.Select(entry => entry.Row)];
    }

    private static bool Fits(IPart part, Place place, Chassis chassis)
    {
        if (chassis.PartAt(place) is not null || SlotFit.Refusal(place.Takes, part.ModelId, part.Fits) is not null)
        {
            return false;
        }

        // the case goes on an empty desk, and only the case; every other place needs the case on the desk
        return place == Chassis.DeskPlace ? part.Unit == chassis.Unit && !chassis.IsOnDesk : chassis.IsOnDesk;
    }

    private static int Checked(int level) =>
        level is >= CareerSettings.LowestHintLevel and <= CareerSettings.HighestHintLevel ? level : throw new ArgumentOutOfRangeException(nameof(level), level, "the hint level is from 1 to 10");
}
