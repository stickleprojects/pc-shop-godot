using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace PcShop.Core;

/// <summary>
/// Reads parts by id. It does not know where the files are: it is given a function that returns a part's data text, or null when there is no such part
/// (the game reads <c>res://assets/parts/&lt;id&gt;/part.json</c>). Every error starts with the part's id and names the fact.
/// </summary>
public sealed class PartCatalogue
{
    private const string NameKey = "name";
    private const string FitsKey = "fits";
    private const string PriceKey = "price";
    private const string SlotsKey = "slots";
    private const string PowerKey = "power";
    private const string PointKey = "point";
    private const string TakesKey = "takes";

    private readonly Func<string, string?> _read;

    /// <summary>A catalogue that reads a part's data text through <paramref name="read"/>.</summary>
    /// <param name="read">Returns the text of the part with the id it is given, or null when there is no such part.</param>
    public PartCatalogue(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        _read = read;
    }

    /// <summary>The part with the id <paramref name="id"/>, or the first error found, which starts with the id.</summary>
    public ModelDataResult<Part> Find(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (PartId.Problem(id) is { } problem)
        {
            return ModelDataResult<Part>.Fail(problem);
        }

        var text = _read(id);
        if (text is null)
        {
            return ModelDataResult<Part>.Fail($"{id}: there is no such part (no part.json for it)");
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            var json = ShopJson.Root(document.RootElement);
            var name = json.Text(NameKey);
            var kind = PartId.KindOf(id);
            var fits = kind == CaseModel.KindId && !json.Has(FitsKey) ? null : json.Text(FitsKey);
            int? price = json.Has(PriceKey) ? json.PositiveWholeNumber(PriceKey) : null;
            var (facts, words) = PartKinds.ReadFacts(kind, json);
            var slots = json.Has(SlotsKey) ? ReadSlots(json) : [];
            var power = json.Has(PowerKey) ? PartPower.Read(json.Object(PowerKey)) : null;
            json.End();
            return ModelDataResult<Part>.Ok(new Part(id, name, fits, facts, slots, price, words, power));
        }
        catch (ShopDataException e)
        {
            return ModelDataResult<Part>.Fail($"{id}: {e.Message}");
        }
        catch (JsonException e)
        {
            return ModelDataResult<Part>.Fail($"{id}: the part's data is not valid JSON: {e.Message}");
        }
    }

    // The part's own slots, each a named point and the kind of part it takes; a point is named once and starts with the slot prefix.
    private static List<PartSlot> ReadSlots(ShopJson json)
    {
        var slots = new List<PartSlot>();
        foreach (var entry in json.Objects(SlotsKey))
        {
            var point = entry.Text(PointKey);
            if (!point.StartsWith(SlotPoints.Prefix, StringComparison.Ordinal))
            {
                throw new ShopDataException($"'{entry.Where(PointKey)}' is not a slot: a slot's name starts with '{SlotPoints.Prefix}'");
            }

            if (slots.Any(slot => slot.Point == point))
            {
                throw new ShopDataException($"'{entry.Where(PointKey)}' names '{point}' twice");
            }

            slots.Add(new PartSlot(point, entry.Text(TakesKey)));
            entry.End();
        }

        return slots;
    }
}
