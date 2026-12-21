using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;

namespace PcShop.Presentation;

/// <summary>One line of the bin's list: what the player reads, and which part it is when it stands for one.</summary>
/// <param name="Text">The line: the part by kind and where it was (<c>hard disk (was in drive 1)</c>), or the loose screws with their count.</param>
/// <param name="Unit">The hidden id of the part the line stands for, so that taking it from the list finds it; null for the screws' line.</param>
/// <param name="Count">How many things the line stands for: 1 for a part, the number of screws for the screws' line.</param>
public sealed record BinRow(string Text, UnitId? Unit, int Count);

/// <summary>
/// The rows of the parts bin's list (change 0036, R16): one row for each part in the bin, named by what it is and the place it came from, and one counted row for the loose
/// screws. Worked out from the bin and the chassis when asked: it records nothing of its own, and shows no id.
/// </summary>
public static class BinList
{
    /// <summary>The words for the loose screws' row.</summary>
    public const string LooseScrewsWord = "loose screws";

    /// <summary>The one word for a single loose screw.</summary>
    public const string LooseScrewWord = "loose screw";

    /// <summary>The words for where the case was: on the desk.</summary>
    public const string DeskWords = "on the desk";

    /// <summary>The rows, the parts in the order they were put in, then the screws' row when any screw is out.</summary>
    /// <param name="box">The bin.</param>
    /// <param name="chassis">The case, whose screws that are out are the loose screws.</param>
    public static IReadOnlyList<BinRow> Rows(PartsBox box, Chassis chassis)
    {
        ArgumentNullException.ThrowIfNull(box);
        ArgumentNullException.ThrowIfNull(chassis);
        var rows = new List<BinRow>();
        for (var index = 0; index < box.Count; index++)
        {
            var part = box.At(index);
            rows.Add(new BinRow(Label(part, box.WasIn(part.Unit)), part.Unit, 1));
        }

        var loose = chassis.Screws.Count(screw => screw.IsOut);
        if (loose > 0)
        {
            rows.Add(new BinRow(string.Create(CultureInfo.InvariantCulture, $"{loose} {(loose == 1 ? LooseScrewWord : LooseScrewsWord)}"), null, loose));
        }

        return rows;
    }

    /// <summary>The part by its kind and where it was: <c>hard disk (was in drive 1)</c>; by its kind alone when that is not known.</summary>
    public static string Label(IPart part, Place? wasIn)
    {
        ArgumentNullException.ThrowIfNull(part);
        var kind = PartName.KindOf(part);
        return wasIn is { } place ? $"{kind} (was {Words(place)})" : kind;
    }

    private static string Words(Place place)
    {
        if (place == Chassis.DeskPlace)
        {
            return DeskWords;
        }

        var words = PartName.PlaceWords(place);
        return place.Within is { } within ? $"in {words} of {PartName.PlaceWords(new Place(string.Empty, within))}" : $"in {words}";
    }
}
