using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

/// <summary>AC1, AC2 and AC6 of change 0034: which figures of a part are outside the typical range for its kind, direction and rail, or have none recorded. The parts and ranges are made here: the rule reads only its arguments.</summary>
public class TypicalPowerTests
{
    private const string Rail5 = "+5V";
    private const string Rail12 = "+12V";
    private const string Minus5 = "-5V";
    private const string DiskId = "test/hard-disk/d";
    private const string FanId = "test/fan/f";
    private const string SupplyId = "test/power-supply/p";

    // Each range is different, so a figure judged by another's range shows.
    private static readonly PowerRange Disk5 = new(1, 2, "disk +5V");
    private static readonly PowerRange Disk12 = new(3, 4, "disk +12V");
    private static readonly PowerRange DiskMinus5 = new(1, 2, "disk -5V");
    private static readonly PowerRange Fan5 = new(5, 6, "fan +5V");
    private static readonly PowerRange Supply5 = new(10, 20, "supply +5V");

    private const double Below = 0.5;
    private const double Above = 4.5;
    private const double Inside = 1.5;
    private const double InFanRange = 5.5;
    private const double InDisk12Range = 3.5;
    private const double TooMuchSupplied = 30;

    private static readonly TypicalPower Ranges = new(new Dictionary<PowerRangeKey, PowerRange>
    {
        [new("hard-disk", PowerDirection.Draws, Rail5)] = Disk5,
        [new("hard-disk", PowerDirection.Draws, Rail12)] = Disk12,
        [new("hard-disk", PowerDirection.Draws, Minus5)] = DiskMinus5,
        [new("fan", PowerDirection.Draws, Rail5)] = Fan5,
        [new("power-supply", PowerDirection.Supplies, Rail5)] = Supply5,
    });

    private static Dictionary<string, PowerFigure> Figures(params (string Rail, double Amps)[] rails) => rails.ToDictionary(rail => rail.Rail, rail => new PowerFigure(rail.Amps, "test"));

    private static Part Drawing(string id, params (string Rail, double Amps)[] rails) => Plain(id, null) with { Power = new PartPower(Figures(rails), Figures()) };

    private static Part Supplying(string id, params (string Rail, double Amps)[] rails) => Plain(id, null) with { Power = new PartPower(Figures(), Figures(rails)) };

    [Fact]
    public void Only_the_figures_outside_their_range_are_returned_each_named_with_its_figure_and_range()
    {
        var found = Ranges.Outside(Drawing(DiskId, (Rail5, Below), (Rail12, Above), (Minus5, Inside)));
        Assert.Equal(
            [
                new PowerOutlier(DiskId, PowerDirection.Draws, Rail5, Below, Disk5, null),
                new PowerOutlier(DiskId, PowerDirection.Draws, Rail12, Above, Disk12, null),
            ],
            found);
        Assert.Equal([new PowerOutlier(SupplyId, PowerDirection.Supplies, Rail5, TooMuchSupplied, Supply5, null)], Ranges.Outside(Supplying(SupplyId, (Rail5, TooMuchSupplied))));
    }

    [Fact]
    public void A_part_with_every_figure_inside_or_with_no_figures_gives_none()
    {
        Assert.Empty(Ranges.Outside(Drawing(DiskId, (Rail5, Inside), (Rail12, InDisk12Range))));
        Assert.Empty(Ranges.Outside(Plain(DiskId, null)));
    }

    [Fact]
    public void Each_figure_is_judged_by_the_range_of_its_own_kind_and_rail()
    {
        Assert.Empty(Ranges.Outside(Drawing(FanId, (Rail5, InFanRange))));
        Assert.Single(Ranges.Outside(Drawing(DiskId, (Rail5, InFanRange))));
        Assert.Empty(Ranges.Outside(Drawing(DiskId, (Rail12, InDisk12Range))));
        Assert.Single(Ranges.Outside(Drawing(DiskId, (Rail5, InDisk12Range))));
    }

    [Theory]
    [InlineData("test/cpu/c", PowerDirection.Draws, Rail5, MissingRange.Kind, "no typical range is recorded for the kind 'cpu'")]
    [InlineData(FanId, PowerDirection.Supplies, Rail5, MissingRange.Direction, "no typical range is recorded for the direction: a fan that supplies")]
    [InlineData(SupplyId, PowerDirection.Draws, Rail5, MissingRange.Direction, "no typical range is recorded for the direction: a power-supply that draws")]
    [InlineData(FanId, PowerDirection.Draws, Rail12, MissingRange.Rail, "no typical range is recorded for the rail +12V of a fan that draws")]
    public void A_figure_with_no_recorded_range_is_a_note_that_says_what_has_none(string id, PowerDirection direction, string rail, MissingRange missing, string words)
    {
        var part = direction == PowerDirection.Draws ? Drawing(id, (rail, Inside)) : Supplying(id, (rail, Inside));
        Assert.Equal([new PowerOutlier(id, direction, rail, Inside, null, missing)], Ranges.Outside(part));
        var note = Assert.Single(Note(part));
        Assert.Equal(Severity.Note, note.Severity);
        Assert.Contains(words, note.Message, System.StringComparison.Ordinal);
    }

    [Fact]
    public void A_figure_outside_its_range_is_a_note_with_the_figure_and_the_range()
    {
        var part = Drawing(DiskId, (Rail5, Above));
        Assert.True(new TypicalPowerRule(Ranges).Applies(Fitted(part, string.Empty)));
        Assert.False(new TypicalPowerRule(Ranges).Applies(Fitted(Plain(DiskId, null), string.Empty)));
        Assert.Equal(new MachineProblem(DiskId, TypicalPowerRule.Kind, "draws 4.50 A on +5V, outside the typical 1.00 A to 2.00 A for a hard-disk", Severity.Note), Assert.Single(Note(part)));
    }

    private static List<MachineProblem> Note(Part part) =>
        new TypicalPowerRule(Ranges).Problems(Fitted(part, string.Empty), Conditions(new Dictionary<string, byte[]>())).ToList();
}
