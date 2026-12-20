using System;
using System.Collections.Generic;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class ModelDataTests
{
    // The case model's view limits (docs/model-data.md), which the tests share.
    private const double ElevationMax = TestValues.CaseElevationMax;
    private const double StartElevation = TestValues.CaseStartElevation;
    private const double ZoomOut = TestValues.CaseZoomOut;
    private const double ZoomIn = TestValues.CaseZoomIn;

    // Another zoom-in limit, in the cases that are refused for something else: below the zoom-out limit, as the data needs.
    private const double OtherZoomIn = ZoomIn * 0.5;

    // An elevation past straight up, and a step in degrees that puts one just outside a limit.
    private const double BeyondVertical = 95;
    private const double OutsideBy = 10;
    private const double JustOutside = 1;

    // The case's cover travel, in metres.
    private const double CoverTravel = 0.42;

    private static Dictionary<string, object?> Extras(string key, object? value) =>
        new() { [key] = value };

    // The same numbers as ValidView, as the types a model file can hold: int, long, float, double and decimal.
    private static readonly List<object?> MixedTypes = [0, (long)ElevationMax, (float)StartElevation, ZoomOut, (decimal)ZoomIn];

    // The values the case model carries today (docs/model-data.md).
    private static readonly double[] ValidView = [0.0, ElevationMax, StartElevation, ZoomOut, ZoomIn];

    [Fact]
    public void ParseView_reads_valid_limits()
    {
        var result = ModelData.ParseView(Extras("view.closed", ValidView));
        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.Equal(new ViewLimits(0, ElevationMax, StartElevation, ZoomOut, ZoomIn), result.Value);
    }

    [Fact]
    public void ParseView_accepts_floats_ints_and_object_lists()
    {
        var mixed = MixedTypes;
        var result = ModelData.ParseView(Extras("view.closed", mixed));
        Assert.True(result.IsValid);
        Assert.Equal(ElevationMax, result.Value.ElevationMax);
    }

    [Fact]
    public void ParseView_missing_key_is_named()
    {
        var result = ModelData.ParseView(new Dictionary<string, object?>());
        Assert.False(result.IsValid);
        Assert.Contains("missing 'view.closed'", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseView_null_value_is_missing()
    {
        Assert.False(ModelData.ParseView(Extras("view.closed", null)).IsValid);
    }

    [Theory]
    [InlineData("text")]
    [InlineData(5.0)]
    public void ParseView_not_a_list_is_refused(object notAList)
    {
        var result = ModelData.ParseView(Extras("view.closed", notAList));
        Assert.False(result.IsValid);
        Assert.Contains($"list of {ValidView.Length} numbers", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseView_wrong_count_is_refused()
    {
        var tooFew = new[] { 0.0, ElevationMax, StartElevation };
        var result = ModelData.ParseView(Extras("view.closed", tooFew));
        Assert.False(result.IsValid);
        Assert.Contains($"{ValidView.Length} numbers, not {tooFew.Length}", result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("x")]
    [InlineData(true)]
    [InlineData(null)]
    public void ParseView_non_number_item_is_refused(object? bad)
    {
        var result = ModelData.ParseView(Extras("view.closed", new object?[] { 0.0, ElevationMax, bad, ZoomOut, OtherZoomIn }));
        Assert.False(result.IsValid);
        Assert.Contains("not a finite number", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseView_non_finite_is_refused()
    {
        Assert.False(ModelData.ParseView(Extras("view.closed", new[] { 0.0, double.NaN, StartElevation, ZoomOut, OtherZoomIn })).IsValid);
        Assert.False(ModelData.ParseView(Extras("view.closed", new[] { 0.0, ElevationMax, StartElevation, double.PositiveInfinity, OtherZoomIn })).IsValid);
    }

    [Fact]
    public void ParseView_unconvertible_item_is_refused()
    {
        var result = ModelData.ParseView(Extras("view.closed", new object?[] { 0.0, ElevationMax, new object(), ZoomOut, OtherZoomIn }));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void ParseView_item_that_cannot_convert_to_a_number_is_refused()
    {
        var result = ModelData.ParseView(Extras("view.closed", new object?[] { 0.0, ElevationMax, DateTime.UtcNow, ZoomOut, OtherZoomIn }));
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(-OutsideBy, ElevationMax, StartElevation, ZoomOut, OtherZoomIn)]
    [InlineData(0.0, BeyondVertical, StartElevation, ZoomOut, OtherZoomIn)]
    [InlineData(ElevationMax + OutsideBy, ElevationMax, ElevationMax + OutsideBy, ZoomOut, OtherZoomIn)]
    public void ParseView_bad_elevation_range_is_refused(double a, double b, double c, double d, double e)
    {
        var result = ModelData.ParseView(Extras("view.closed", new[] { a, b, c, d, e }));
        Assert.False(result.IsValid);
        Assert.Contains("elevation range", result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-JustOutside)]
    [InlineData(ElevationMax + JustOutside)]
    public void ParseView_start_outside_range_is_refused(double start)
    {
        var result = ModelData.ParseView(Extras("view.closed", new[] { 0.0, ElevationMax, start, ZoomOut, OtherZoomIn }));
        Assert.False(result.IsValid);
        Assert.Contains("start elevation", result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ZoomOut, 0.0)]
    [InlineData(ZoomIn, ZoomOut)]
    [InlineData(ZoomOut, ZoomOut)]
    public void ParseView_bad_zoom_is_refused(double zoomOut, double zoomIn)
    {
        var result = ModelData.ParseView(Extras("view.closed", new[] { 0.0, ElevationMax, StartElevation, zoomOut, zoomIn }));
        Assert.False(result.IsValid);
        Assert.Contains("zoom", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseLabel_trims_the_text()
    {
        var result = ModelData.ParseLabel(Extras("label", "  Power switch "));
        Assert.True(result.IsValid);
        Assert.Equal("Power switch", result.Value);
    }

    [Fact]
    public void ParseLabel_missing_is_named()
    {
        var result = ModelData.ParseLabel(new Dictionary<string, object?>());
        Assert.Contains("missing 'label'", result.Error, StringComparison.Ordinal);
        Assert.False(ModelData.ParseLabel(Extras("label", null)).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(3)]
    public void ParseLabel_not_a_text_is_refused(object bad)
    {
        var result = ModelData.ParseLabel(Extras("label", bad));
        Assert.False(result.IsValid);
        Assert.Contains("non-empty text", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseCoverTravel_reads_a_distance()
    {
        Assert.Equal(CoverTravel, ModelData.ParseCoverTravel(Extras("cover.travel", CoverTravel)).Value);
    }

    [Fact]
    public void ParseCoverTravel_missing_is_named()
    {
        var result = ModelData.ParseCoverTravel(new Dictionary<string, object?>());
        Assert.Contains("missing 'cover.travel'", result.Error, StringComparison.Ordinal);
        Assert.False(ModelData.ParseCoverTravel(Extras("cover.travel", null)).IsValid);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-CoverTravel)]
    [InlineData("far")]
    [InlineData(double.NaN)]
    public void ParseCoverTravel_bad_value_is_refused(object bad)
    {
        var result = ModelData.ParseCoverTravel(Extras("cover.travel", bad));
        Assert.False(result.IsValid);
        Assert.Contains("positive number", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Value_of_an_invalid_result_throws_with_the_error()
    {
        var result = ModelData.ParseLabel(new Dictionary<string, object?>());
        var e = Assert.Throws<InvalidOperationException>(() => result.Value);
        Assert.Equal(result.Error, e.Message);
    }

    [Fact]
    public void Null_extras_throw()
    {
        Assert.Throws<ArgumentNullException>(() => ModelData.ParseView(null!));
        Assert.Throws<ArgumentNullException>(() => ModelData.ParseLabel(null!));
        Assert.Throws<ArgumentNullException>(() => ModelData.ParseCoverTravel(null!));
    }

    private static readonly float[] ValidHandView = [0f, -QuarterTurnDegrees, 0f];

    // The turn a part is shown at, in degrees.
    private const float QuarterTurnDegrees = 90;

    [Fact]
    public void ParseHandView_reads_three_numbers_as_a_turn_in_degrees()
    {
        var result = ModelData.ParseHandView(Extras("hand.view", ValidHandView));
        Assert.True(result.IsValid);
        Assert.Equal(new Godot.Vector3(0, -QuarterTurnDegrees, 0), result.Value);
    }

    [Fact]
    public void ParseHandView_accepts_whole_numbers_and_object_lists()
    {
        var result = ModelData.ParseHandView(Extras("hand.view", new List<object?> { 0, (long)QuarterTurnDegrees, (decimal)0 }));
        Assert.True(result.IsValid);
        Assert.Equal(QuarterTurnDegrees, result.Value.Y);
    }

    [Fact]
    public void ParseHandView_missing_is_named()
    {
        var result = ModelData.ParseHandView(new Dictionary<string, object?>());
        Assert.False(result.IsValid);
        Assert.Contains("missing 'hand.view'", result.Error, StringComparison.Ordinal);
        Assert.False(ModelData.ParseHandView(Extras("hand.view", null)).IsValid);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Theory]
    [InlineData("text")]
    [InlineData(5)]
    [InlineData(true)]
    public void ParseHandView_not_a_list_is_refused(object bad)
    {
        var result = ModelData.ParseHandView(Extras("hand.view", bad));
        Assert.False(result.IsValid);
        Assert.Contains("'hand.view' must be a list of 3 numbers", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseHandView_wrong_count_is_named()
    {
        var two = ModelData.ParseHandView(Extras("hand.view", new[] { 0.0, 1.0 }));
        Assert.False(two.IsValid);
        Assert.Contains("'hand.view' must hold 3 numbers, not 2", two.Error, StringComparison.Ordinal);
        Assert.False(ModelData.ParseHandView(Extras("hand.view", new[] { 0.0, 1.0, 0.0, 1.0 })).IsValid);
        Assert.False(ModelData.ParseHandView(Extras("hand.view", Array.Empty<double>())).IsValid);
    }

    [Fact]
    public void ParseHandView_a_value_that_is_not_a_finite_number_is_named()
    {
        foreach (var bad in new object?[] { "x", null, true, double.NaN, double.PositiveInfinity })
        {
            var result = ModelData.ParseHandView(Extras("hand.view", new List<object?> { 0.0, bad, 0.0 }));
            Assert.False(result.IsValid);
            Assert.Contains("'hand.view' holds a value that is not a finite number", result.Error, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ParseLabelClose_reads_and_trims_the_text()
    {
        var result = ModelData.ParseLabelClose(Extras("label.close", "  Graphics chip "));
        Assert.True(result.IsValid);
        Assert.Equal("Graphics chip", result.Value);
    }

    [Fact]
    public void ParseLabelClose_missing_is_named_and_the_part_keeps_its_label()
    {
        var result = ModelData.ParseLabelClose(Extras("label", "VGA card"));
        Assert.False(result.IsValid);
        Assert.Contains("missing 'label.close'", result.Error, StringComparison.Ordinal);
        Assert.False(ModelData.ParseLabelClose(Extras("label.close", null)).IsValid);
        Assert.Equal("VGA card", ModelData.ParseLabel(Extras("label", "VGA card")).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(5)]
    public void ParseLabelClose_not_a_text_is_refused(object bad)
    {
        var result = ModelData.ParseLabelClose(Extras("label.close", bad));
        Assert.False(result.IsValid);
        Assert.Contains("'label.close' must be a non-empty text", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_model_without_the_new_keys_still_reads_and_is_simply_not_viewable()
    {
        var extras = Extras("label", "Power switch");
        Assert.True(ModelData.ParseLabel(extras).IsValid);
        Assert.False(ModelData.ParseHandView(extras).IsValid);
        Assert.False(ModelData.ParseLabelClose(extras).IsValid);
    }
}
