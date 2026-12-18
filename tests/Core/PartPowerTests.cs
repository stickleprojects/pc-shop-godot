using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// AC19 of change 0019: every shipped part that has power figures gives a figure on each rail it uses, with a source; each lies in the range recorded here as
/// typical for the period for that kind of part, direction and rail, with the source of the range beside it; and nothing in <c>src/</c> reads the figures to change play.
/// </summary>
public class PartPowerTests
{
    // The typical range for each kind of part, direction ("supplies" or "draws") and rail, with the source of the range beside it (typical_power.json).
    private sealed record Range(double Min, double Max, string Source);

    private static Dictionary<(string Kind, string Direction, string Rail), Range> Typical()
    {
        var result = new Dictionary<(string, string, string), Range>();
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "tests", "Core", "typical_power.json")));
        foreach (var kind in document.RootElement.EnumerateObject().Where(property => property.Value.ValueKind == JsonValueKind.Object))
        {
            foreach (var direction in kind.Value.EnumerateObject())
            {
                foreach (var rail in direction.Value.EnumerateObject())
                {
                    result[(kind.Name, direction.Name, rail.Name)] = new Range(
                        rail.Value.GetProperty("min").GetDouble(), rail.Value.GetProperty("max").GetDouble(), rail.Value.GetProperty("source").GetString()!);
                }
            }
        }

        return result;
    }

    // The shipped parts that have power figures, and the rails they must give: a power supply supplies all four, a disk draws +12V and +5V, the VGA card +5V.
    private const string PowerSupplyId = "base/power-supply/abc1";
    private const string DiskId = "base/hard-disk/hd40";
    private const string CardId = "base/graphics-card/vga16";

    private const string Supplies = "supplies";
    private const string Draws = "draws";
    private const string FiveVolts = "+5V";
    private const string TwelveVolts = "+12V";
    private const string MinusFiveVolts = "-5V";
    private const string MinusTwelveVolts = "-12V";

    private static IEnumerable<(string Id, string Direction, string Rail, PowerFigure Figure)> Figures(Part part)
    {
        foreach (var (rail, figure) in part.Power?.Draws ?? new Dictionary<string, PowerFigure>())
        {
            yield return (part.Id, Draws, rail, figure);
        }

        foreach (var (rail, figure) in part.Power?.Supplies ?? new Dictionary<string, PowerFigure>())
        {
            yield return (part.Id, Supplies, rail, figure);
        }
    }

    private static List<Part> ShippedParts()
    {
        var catalogue = TestParts.Catalogue;
        return [.. Directory.GetFiles(TestParts.Shipped, "part.json", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(TestParts.Shipped, Path.GetDirectoryName(file)!).Replace(Path.DirectorySeparatorChar, PartId.Separator))
            .Order(StringComparer.Ordinal)
            .Select(id => catalogue.Find(id).Value)];
    }

    [Fact]
    public void The_power_supply_supplies_each_rail_and_the_disk_and_the_card_draw_the_rails_they_use()
    {
        var catalogue = TestParts.Catalogue;
        Assert.Equal([TwelveVolts, FiveVolts, MinusTwelveVolts, MinusFiveVolts], [.. catalogue.Find(PowerSupplyId).Value.Power!.Supplies.Keys.Order(StringComparer.Ordinal)]);
        Assert.Equal([TwelveVolts, FiveVolts], [.. catalogue.Find(DiskId).Value.Power!.Draws.Keys.Order(StringComparer.Ordinal)]);
        Assert.Equal([FiveVolts], [.. catalogue.Find(CardId).Value.Power!.Draws.Keys]);
        Assert.Equal([FiveVolts], [.. catalogue.Find("base/cpu/c386").Value.Power!.Draws.Keys]);
        Assert.Equal([FiveVolts], [.. catalogue.Find("base/memory/simm1m").Value.Power!.Draws.Keys]);
        Assert.Equal([FiveVolts], [.. catalogue.Find("base/floppy-drive/fd35").Value.Power!.Draws.Keys]);
        Assert.Null(catalogue.Find("base/drive-controller/dc16").Value.Power); // no period figure found (its README says so)
    }

    [Fact]
    public void Every_figure_has_a_source()
    {
        foreach (var (id, _, rail, figure) in ShippedParts().SelectMany(Figures))
        {
            Assert.False(string.IsNullOrWhiteSpace(figure.Source), $"{id}: {rail} has no source");
        }
    }

    [Fact]
    public void Every_figure_is_in_the_range_typical_for_its_kind_direction_and_rail()
    {
        var typical = Typical();
        var used = new HashSet<(string Kind, string Direction, string Rail)>();
        foreach (var part in ShippedParts())
        {
            foreach (var (id, direction, rail, figure) in Figures(part))
            {
                Assert.True(typical.TryGetValue((part.Kind, direction, rail), out var range), $"{id}: no typical range is recorded for a {part.Kind} that {direction} on {rail}");
                Assert.False(string.IsNullOrWhiteSpace(range!.Source), $"{id}: the range for {rail} has no source");
                Assert.True(figure.Amps >= range.Min && figure.Amps <= range.Max, $"{id}: {rail} {direction} {figure.Amps} A, outside the typical {range.Min} to {range.Max} A");
                used.Add((part.Kind, direction, rail));
            }
        }

        Assert.Equal(typical.Keys.Order().ToList(), used.Order().ToList()); // every recorded range is used by a shipped part, so none is left unchecked (a second part of a kind adds no range)
    }

    [Fact]
    public void A_figure_outside_the_typical_range_is_caught()
    {
        var supply = new Part("test/power-supply/weak", "Weak", "power-supply", new Dictionary<string, double>(), [], Power: new PartPower(
            new Dictionary<string, PowerFigure>(), new Dictionary<string, PowerFigure> { [FiveVolts] = new(1, "x") }));
        var (_, direction, rail, figure) = Figures(supply).Single();
        var range = Typical()[(supply.Kind, direction, rail)];
        Assert.True(figure.Amps < range.Min);
    }

    [Fact]
    public void Nothing_in_src_reads_the_figures_but_the_classes_that_hold_them()
    {
        var holders = new[] { "PartPower.cs", "Part.cs", "PartCatalogue.cs", "PowerRule.cs", "PartReport.cs", "PartReportText.cs" }; // PowerRule is the machine check that compares the figures (0027); PartReport and PartReportText only list them in the part test bench report (0028)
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
