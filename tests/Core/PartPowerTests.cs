using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// AC19 of change 0019: every shipped part that has power figures gives a figure on each rail it uses, with a source; each lies in the range recorded here as
/// typical for the period for that kind of part, direction and rail (<c>data/typical_power.json</c>, <see cref="TypicalPower"/>), with the source of the range beside it; and nothing in <c>src/</c> reads the figures to change play.
/// </summary>
public class PartPowerTests
{
    private static List<Part> ShippedParts()
    {
        var catalogue = TestParts.Catalogue;
        return [.. Directory.GetFiles(TestParts.Shipped, "part.json", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(TestParts.Shipped, Path.GetDirectoryName(file)!).Replace(Path.DirectorySeparatorChar, PartId.Separator))
            .Order(StringComparer.Ordinal)
            .Select(id => catalogue.Find(id).Value)];
    }

    [Fact]
    public void The_shipped_machine_draws_no_more_than_its_power_supply_gives_on_any_rail()
    {
        var problems = ShopTests.Shipped().Parts.Build.Problems(HardDiskNoteTests.Shipped()).Where(problem => problem.Kind == PowerRule.Kind);
        Assert.Empty(problems);
    }

    [Fact]
    public void Every_figure_is_in_the_range_typical_for_its_kind_direction_and_rail()
    {
        var ranges = TestParts.Ranges;
        var used = new HashSet<PowerRangeKey>();
        foreach (var part in ShippedParts())
        {
            Assert.Empty(ranges.Outside(part));
            used.UnionWith((part.Power?.Draws.Keys ?? []).Select(rail => new PowerRangeKey(part.Kind, PowerDirection.Draws, rail)));
            used.UnionWith((part.Power?.Supplies.Keys ?? []).Select(rail => new PowerRangeKey(part.Kind, PowerDirection.Supplies, rail)));
        }

        Assert.All(ranges.Ranges.Values, range => Assert.False(string.IsNullOrWhiteSpace(range.Source)));
        Assert.Equal(ranges.Ranges.Keys.Select(Name).Order().ToList(), used.Select(Name).Order().ToList()); // every recorded range is used by a shipped part, so none is left unchecked (a second part of a kind adds no range)
    }

    private static string Name(PowerRangeKey key) => key.ToString();

    [Fact]
    public void Nothing_in_src_reads_the_figures_but_the_classes_that_hold_them()
    {
        var holders = new[] { "PartPower.cs", "Part.cs", "PartCatalogue.cs", "PowerRule.cs", "TypicalPower.cs", "TypicalPowerRule.cs", "PowerRangesConfig.cs" }; // PowerRule, TypicalPower and TypicalPowerRule are the machine check's comparisons of the figures (0027, 0034), PowerRangesConfig the ranges' file
        var readers = Directory.GetFiles(Path.Combine(ShopTests.RepoRoot(), "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => !holders.Contains(Path.GetFileName(file)))
            .Where(file =>
            {
                var text = File.ReadAllText(file);
                return text.Contains("PartPower", StringComparison.Ordinal) || text.Contains("PowerFigure", StringComparison.Ordinal)
                    || text.Contains(".Draws", StringComparison.Ordinal) || text.Contains(".Supplies", StringComparison.Ordinal);
            })
            .Select(Path.GetFileName);
        Assert.Empty(readers);
    }
}
