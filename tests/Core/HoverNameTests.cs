using System;
using System.Collections.Generic;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>The name the player sees over a part comes from the part's data, and a part that cannot show it is an error that names the part (0019, Kieron, 17 Dec 2026).</summary>
public class HoverNameTests
{
    private const string FanId = "test/fan/f1";
    private const string CaseId = "test/case/c1";
    private const string DataName = "Quiet fan";

    private static Part Of(string id, string name) => new(id, name, "fan", new Dictionary<string, double>(), []);

    [Fact]
    public void The_name_is_the_one_in_the_part_s_data()
    {
        var name = HoverName.For(Of(FanId, DataName), modelIsLabelled: true);
        Assert.True(name.IsValid);
        Assert.Equal(DataName, name.Value);
    }

    [Fact]
    public void A_part_whose_model_has_no_label_of_its_own_is_an_error_that_names_the_part_and_its_name()
    {
        var name = HoverName.For(Of(FanId, DataName), modelIsLabelled: false);
        Assert.False(name.IsValid);
        Assert.StartsWith($"{FanId}:", name.Error, StringComparison.Ordinal);
        Assert.Contains($"'{DataName}'", name.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_part_with_no_name_is_an_error_that_names_the_part(string empty)
    {
        var name = HoverName.For(Of(FanId, empty), modelIsLabelled: true);
        Assert.False(name.IsValid);
        Assert.StartsWith($"{FanId}:", name.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_case_keeps_the_labels_its_model_has_whether_or_not_its_own_node_is_labelled(bool labelled)
    {
        var name = HoverName.For(Of(CaseId, "Case"), labelled);
        Assert.True(name.IsValid);
        Assert.Null(name.Value);
    }

    [Fact]
    public void A_missing_part_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => HoverName.For(null!, modelIsLabelled: true));
    }
}
