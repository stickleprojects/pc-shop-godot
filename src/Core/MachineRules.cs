using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace PcShop.Core;

/// <summary>What the data says about one type of slot (<c>drive-5.25</c>).</summary>
/// <param name="Opening">The measurements of the slot's opening that a part must not exceed, in metres, by name (<see cref="Measurements"/>); the measurements it leaves out are free. Empty for a type that fixes none (an ISA slot fixes only its connector, which the type covers).</param>
/// <param name="Standard">The standard size of a part for the slot, in metres, by measurement; empty when the type has none. A part larger than this and still fitting gets a note.</param>
/// <param name="StandardSource">Where the standard size comes from; null when there is no standard size.</param>
public sealed record SlotTypeRules(IReadOnlyDictionary<string, double> Opening, IReadOnlyDictionary<string, double> Standard, string? StandardSource);

/// <summary>
/// The numbers the machine check works from, read from <c>data/machine_rules.json</c> (docs/model-data.md): for each type of slot, the measurements that
/// have to match and the standard size. Every key is checked, a missing, mistyped or unknown key is an error, and each error names its key.
/// </summary>
public sealed class MachineRules
{
    private const string SlotTypesKey = "slotTypes";
    private const string OpeningKey = "opening";
    private const string StandardKey = "standard";
    private const string SizesKey = "sizes";
    private const string SourceKey = "source";
    private const string TouchAllowanceKey = "touchAllowance";

    private readonly IReadOnlyDictionary<string, SlotTypeRules> _slotTypes;

    private MachineRules(IReadOnlyDictionary<string, SlotTypeRules> slotTypes, double touchAllowance)
    {
        _slotTypes = slotTypes;
        TouchAllowance = touchAllowance;
    }

    /// <summary>How far two boxes may overlap, in metres, and still only touch (the models' drawing and rounding error): an overlap of no more than this is not an overlap.</summary>
    public double TouchAllowance { get; }

    /// <summary>The names of the slot types the data knows.</summary>
    public IEnumerable<string> SlotTypeNames => _slotTypes.Keys;

    /// <summary>The data for the slot type <paramref name="takes"/>, or null when the data has none.</summary>
    public SlotTypeRules? SlotType(string takes)
    {
        ArgumentNullException.ThrowIfNull(takes);
        return _slotTypes.TryGetValue(takes, out var rules) ? rules : null;
    }

    /// <summary>Reads and checks the rules text: the rules, or the first error found, naming its key.</summary>
    /// <param name="json">The text of <c>machine_rules.json</c>.</param>
    public static ModelDataResult<MachineRules> Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = ShopJson.Root(document.RootElement);
            var types = ReadSlotTypes(root.Object(SlotTypesKey));
            var touch = root.PositiveNumber(TouchAllowanceKey);
            root.End();
            return ModelDataResult<MachineRules>.Ok(new MachineRules(types, touch));
        }
        catch (ShopDataException e)
        {
            return ModelDataResult<MachineRules>.Fail(e.Message);
        }
        catch (JsonException e)
        {
            return ModelDataResult<MachineRules>.Fail($"the rules are not valid JSON: {e.Message}");
        }
    }

    private static Dictionary<string, SlotTypeRules> ReadSlotTypes(ShopJson slotTypes)
    {
        if (slotTypes.Keys.Count == 0)
        {
            throw new ShopDataException($"'{slotTypes.Where(string.Empty).TrimEnd('.')}' must hold at least one slot type");
        }

        var result = new Dictionary<string, SlotTypeRules>();
        foreach (var takes in slotTypes.Keys)
        {
            var entry = slotTypes.Object(takes);
            var opening = ReadMeasurements(entry.Object(OpeningKey), mayBeEmpty: true);
            var standard = new Dictionary<string, double>();
            string? source = null;
            if (entry.Has(StandardKey))
            {
                var standardJson = entry.Object(StandardKey);
                standard = ReadMeasurements(standardJson.Object(SizesKey), mayBeEmpty: false);
                source = standardJson.Text(SourceKey);
                standardJson.End();
            }

            entry.End();
            result[takes] = new SlotTypeRules(opening, standard, source);
        }

        return result;
    }

    // An object whose keys are measurements (width, reach, length), each a size in metres more than 0.
    private static Dictionary<string, double> ReadMeasurements(ShopJson sizes, bool mayBeEmpty)
    {
        var result = new Dictionary<string, double>();
        foreach (var name in sizes.Keys)
        {
            if (!Measurements.Exists(name))
            {
                throw new ShopDataException($"'{sizes.Where(name)}' is not a measurement the check knows: use {string.Join(", ", Measurements.Names)}");
            }

            result[name] = sizes.PositiveNumber(name);
        }

        if (result.Count == 0 && !mayBeEmpty)
        {
            throw new ShopDataException($"'{sizes.Where(string.Empty).TrimEnd('.')}' must hold at least one measurement");
        }

        sizes.End();
        return result;
    }
}
