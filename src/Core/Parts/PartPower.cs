using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Jobs;

namespace PcShop.Core.Parts;

/// <summary>One current on one rail, in amperes, with the period reference it comes from (docs/parts.md, Power).</summary>
/// <param name="Amps">The current, more than 0.</param>
/// <param name="Source">Where the figure comes from: a manual or data sheet, its place in it, and what the figure is there (a typical or a peak value).</param>
public sealed record PowerFigure(double Amps, string Source);

/// <summary>
/// The power a part draws or supplies, per rail, as its <c>part.json</c> gives it. The game stores and checks the figures and does nothing with them yet
/// (the parts validator, a later change, compares what a machine draws with what its power supply supplies).
/// </summary>
/// <param name="Draws">What the part takes from each rail it uses; empty when it takes none.</param>
/// <param name="Supplies">What the part can give on each rail it supplies, up to the limit; empty when it supplies none.</param>
public sealed record PartPower(IReadOnlyDictionary<string, PowerFigure> Draws, IReadOnlyDictionary<string, PowerFigure> Supplies)
{
    /// <summary>The rails a figure can be given for, by name, in the order a power supply lists them.</summary>
    public static IReadOnlyList<string> Rails { get; } = ["+5V", "+12V", "-5V", "-12V"];

    private const string DrawsKey = "draws";
    private const string SuppliesKey = "supplies";
    private const string AmpsKey = "amps";
    private const string SourceKey = "source";

    /// <summary>Reads a part's <c>power</c> object: <c>draws</c> and/or <c>supplies</c> (at least one), each rail in it with its <c>amps</c> and <c>source</c>.</summary>
    internal static PartPower Read(ShopJson power)
    {
        var draws = power.Has(DrawsKey) ? ReadRails(power.Object(DrawsKey)) : [];
        var supplies = power.Has(SuppliesKey) ? ReadRails(power.Object(SuppliesKey)) : [];
        if (draws.Count == 0 && supplies.Count == 0)
        {
            throw new ShopDataException($"'{power.Where(DrawsKey)}' or '{power.Where(SuppliesKey)}' must be given, with at least one rail");
        }

        power.End();
        return new PartPower(draws, supplies);
    }

    // Each key of the object is a rail, read as an object of its amps and source.
    private static Dictionary<string, PowerFigure> ReadRails(ShopJson group)
    {
        var figures = new Dictionary<string, PowerFigure>();
        foreach (var rail in group.Keys)
        {
            if (!Rails.Contains(rail))
            {
                throw new ShopDataException($"'{group.Where(rail)}' is not a rail the game knows: use {string.Join(", ", Rails)}");
            }

            var entry = group.Object(rail);
            figures[rail] = new PowerFigure(entry.PositiveNumber(AmpsKey), entry.Text(SourceKey));
            entry.End();
        }

        return figures.Count > 0 ? figures : throw new ShopDataException($"'{group.Where(string.Empty).TrimEnd('.')}' must hold at least one rail");
    }
}
