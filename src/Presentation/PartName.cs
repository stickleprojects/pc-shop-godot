using System;
using System.Globalization;
using System.Text.RegularExpressions;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;

namespace PcShop.Presentation;

/// <summary>
/// What the player reads for a part (R1): its kind and its place, such as "the graphics card in slot 1". The hidden id (<see cref="UnitId"/>) is never in it.
/// </summary>
public static partial class PartName
{
    private const string SlotWord = "slot";

    /// <summary>The kind of <paramref name="part"/> in words (<c>graphics card</c>), from its model id.</summary>
    public static string KindOf(IPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return PartId.KindOf(part.ModelId).Replace('-', ' ');
    }

    /// <summary>The place in words: an ISA connector is a slot with its number (<c>slot 3</c>); any other place is named by its point (<c>bay 525 upper</c>).</summary>
    public static string PlaceWords(Place place)
    {
        if (place.Takes == Motherboard.IsaTakes)
        {
            var number = TrailingNumber().Match(place.Point);
            return number.Success ? string.Create(CultureInfo.InvariantCulture, $"{SlotWord} {number.Value}") : SlotWord;
        }

        var point = place.Point.StartsWith($"{SlotWord}.", StringComparison.Ordinal) ? place.Point[(SlotWord.Length + 1)..] : place.Point;
        return point.Replace('_', ' ').Replace('.', ' ');
    }

    /// <summary>The part by its place and kind, <c>the graphics card in slot 1</c>.</summary>
    public static string In(IPart part, Place place) => $"the {KindOf(part)} in {PlaceWords(place)}";

    /// <summary>The part by its kind alone, <c>the graphics card</c>, for a part that is fitted nowhere.</summary>
    public static string Of(IPart part) => $"the {KindOf(part)}";

    [GeneratedRegex("[0-9]+$")]
    private static partial Regex TrailingNumber();
}
