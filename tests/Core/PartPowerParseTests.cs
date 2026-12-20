using System;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>How <see cref="PartCatalogue"/> reads a part's <c>power</c> (docs/model-data.md): rails, draws or supplies, and a source for each figure.</summary>
public class PartPowerParseTests
{
    private const string FanId = "test/fan/f1";
    private const string Source = "Test manual, table 1";
    private const double SpinUpAmps = 0.7; // test figures, not any real part's
    private const double IdleAmps = 0.18;
    private const double SmallLimitAmps = 0.3;
    private const double SmallerLimitAmps = 0.25;
    private const double BigLimitAmps = 2;

    private static PartCatalogue Of(string power) =>
        new(id => id == FanId ? $"{{ \"name\": \"Fan\", \"fits\": \"fan\", \"volumeDb\": 1{power} }}" : null);

    private static string Rail(string rail, string body) => $"\"{rail}\": {{ {body} }}";

    private static string Figure(double amps) => $"\"amps\": {amps.ToString(System.Globalization.CultureInfo.InvariantCulture)}, \"source\": \"{Source}\"";

    [Fact]
    public void A_part_with_no_power_has_none()
    {
        Assert.Null(Of(string.Empty).Find(FanId).Value.Power);
    }

    [Fact]
    public void A_part_that_draws_reads_each_rail_with_its_amps_and_source()
    {
        var power = Of($", \"power\": {{ \"draws\": {{ {Rail("+12V", Figure(SpinUpAmps))}, {Rail("+5V", Figure(IdleAmps))} }} }}").Find(FanId).Value.Power!;
        Assert.Equal(new PowerFigure(SpinUpAmps, Source), power.Draws["+12V"]);
        Assert.Equal(new PowerFigure(IdleAmps, Source), power.Draws["+5V"]);
        Assert.Empty(power.Supplies);
    }

    [Fact]
    public void A_part_that_supplies_reads_its_limit_on_each_rail()
    {
        var power = Of($", \"power\": {{ \"supplies\": {{ {Rail("-5V", Figure(SmallLimitAmps))}, {Rail("-12V", Figure(SmallerLimitAmps))} }} }}").Find(FanId).Value.Power!;
        Assert.Equal(SmallLimitAmps, power.Supplies["-5V"].Amps);
        Assert.Equal(SmallerLimitAmps, power.Supplies["-12V"].Amps);
        Assert.Empty(power.Draws);
    }

    [Fact]
    public void A_part_may_both_draw_and_supply()
    {
        var power = Of($", \"power\": {{ \"draws\": {{ {Rail("+5V", Figure(1))} }}, \"supplies\": {{ {Rail("+12V", Figure(BigLimitAmps))} }} }}").Find(FanId).Value.Power!;
        Assert.Single(power.Draws);
        Assert.Single(power.Supplies);
    }

    [Fact]
    public void The_rails_are_the_four_of_a_power_supply()
    {
        Assert.Equal(["+5V", "+12V", "-5V", "-12V"], PartPower.Rails);
    }

    [Theory]
    [InlineData(", \"power\": {}", "'power.draws' or 'power.supplies' must be given")]
    [InlineData(", \"power\": { \"draws\": {} }", "'power.draws' must hold at least one rail")]
    [InlineData(", \"power\": { \"draws\": { \"+3.3V\": { \"amps\": 1, \"source\": \"x\" } } }", "'power.draws.+3.3V' is not a rail the game knows")]
    [InlineData(", \"power\": { \"draws\": { \"+5V\": { \"source\": \"x\" } } }", "missing 'power.draws.+5V.amps'")]
    [InlineData(", \"power\": { \"draws\": { \"+5V\": { \"amps\": 0, \"source\": \"x\" } } }", "'power.draws.+5V.amps' must be a number more than 0")]
    [InlineData(", \"power\": { \"draws\": { \"+5V\": { \"amps\": \"1\", \"source\": \"x\" } } }", "'power.draws.+5V.amps' must be a number")]
    [InlineData(", \"power\": { \"draws\": { \"+5V\": { \"amps\": 1 } } }", "missing 'power.draws.+5V.source'")]
    [InlineData(", \"power\": { \"draws\": { \"+5V\": { \"amps\": 1, \"source\": \" \" } } }", "'power.draws.+5V.source' must not be empty")]
    [InlineData(", \"power\": { \"draws\": { \"+5V\": { \"amps\": 1, \"source\": \"x\", \"typical\": 1 } } }", "unknown key 'power.draws.+5V.typical'")]
    [InlineData(", \"power\": { \"draws\": { \"+5V\": { \"amps\": 1, \"source\": \"x\" } }, \"watts\": 5 }", "unknown key 'power.watts'")]
    [InlineData(", \"power\": 5", "'power' must be an object")]
    public void Every_mistake_in_power_is_refused_with_the_part_id_first_and_the_key_named(string power, string expected)
    {
        var result = Of(power).Find(FanId);
        Assert.False(result.IsValid);
        Assert.StartsWith(FanId + ": ", result.Error, StringComparison.Ordinal);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
    }
}
