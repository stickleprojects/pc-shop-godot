using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC5, AC7, AC8 and AC9 of change 0034: every part of a library asked on its own, which of them are reported and which of their findings fail.</summary>
public class PartSweepTests
{
    private const string FineId = "test/widget/fine";
    private const string HighId = "test/widget/high";
    private const string UnrecordedId = "test/gadget/new";
    private const string Source = "a test book";

    private static readonly Dictionary<string, string> Parts = new()
    {
        [FineId] = Widget(FineAmps),
        [HighId] = Widget(HighAmps),
        [UnrecordedId] = Widget(FineAmps),
    };

    private const string FineAmps = "0.1";
    private const string HighAmps = "9";

    private static readonly TypicalPower Ranges = new(new Dictionary<PowerRangeKey, PowerRange>
    {
        [new("widget", PowerDirection.Draws, "+5V")] = new(0.05, 0.5, Source),
    });

    private static string Widget(string amps) =>
        $$"""{ "name": "Widget", "fits": "widget", "power": { "draws": { "+5V": { "amps": {{amps}}, "source": "{{Source}}" } } } }""";

    private static PartCatalogue Catalogue => new(id => Parts.GetValueOrDefault(id));

    private static ModelDataResult<PartSweep> Sweep(IEnumerable<string> ids, params string[] shipped) =>
        PartSweep.Of(ids, Catalogue, MachineConditions.PerPart(MachineTestData.Rules(), _ => null, Ranges), shipped.ToHashSet(StringComparer.Ordinal));

    [Fact]
    public void A_library_with_nothing_to_say_adds_nothing()
    {
        var sweep = Sweep([FineId], FineId).Value;
        Assert.Equal(string.Empty, sweep.Text);
        Assert.Equal(MachineReport.Valid, sweep.ExitCode);
    }

    [Theory]
    [InlineData(HighId)]
    [InlineData(UnrecordedId)]
    public void A_figure_that_is_not_typical_is_a_note_that_fails_a_shipped_part_only(string id)
    {
        var other = Sweep([FineId, id]).Value;
        Assert.StartsWith($"{id}: 0 errors, 1 note", other.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(FineId, other.Text, StringComparison.Ordinal);
        Assert.Equal(MachineReport.Valid, other.ExitCode);

        var shipped = Sweep([FineId, id], id).Value;
        Assert.Equal(other.Text, shipped.Text);
        Assert.Equal(MachineReport.Invalid, shipped.ExitCode);
    }

    [Fact]
    public void An_error_fails_a_part_of_any_library()
    {
        // A part with slots and no model to measure them by.
        const string Id = "test/board/bare";
        var catalogue = new PartCatalogue(_ => """{ "name": "Board", "fits": "motherboard", "slots": [ { "point": "slot.isa.1", "takes": "isa" } ] }""");
        var sweep = PartSweep.Of([Id], catalogue, MachineConditions.PerPart(MachineTestData.Rules(), _ => null, Ranges), new HashSet<string>()).Value;
        Assert.Contains("error: test/board/bare has no model", sweep.Text, StringComparison.Ordinal);
        Assert.Equal(MachineReport.Invalid, sweep.ExitCode);
    }

    [Fact]
    public void A_part_that_cannot_be_read_is_named()
    {
        var result = Sweep(["test/widget/absent"]);
        Assert.False(result.IsValid);
        Assert.Contains("test/widget/absent", result.Error, StringComparison.Ordinal);
    }
}
