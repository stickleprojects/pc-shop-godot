using System;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class ModelNamesTests
{
    [Theory]
    [InlineData("screw.M3.01", "screw_M3_01")]
    [InlineData("case_at_desktop", "case_at_desktop")]
    [InlineData("view.closed", "view_closed")]
    public void ToGodotName_replaces_dots_with_underscores(string blender, string godot)
    {
        Assert.Equal(godot, ModelNames.ToGodotName(blender));
    }

    [Fact]
    public void ToBlenderName_finds_the_dotted_name()
    {
        var known = new[] { "screw.M3.01", "screw.M3.02", "case_at_desktop" };
        Assert.Equal("screw.M3.02", ModelNames.ToBlenderName("screw_M3_02", known));
    }

    [Fact]
    public void ToBlenderName_is_null_for_an_unknown_name()
    {
        Assert.Null(ModelNames.ToBlenderName("screw_M3_09", new[] { "screw.M3.01" }));
    }

    [Fact]
    public void ToBlenderName_is_null_when_two_names_collide()
    {
        Assert.Null(ModelNames.ToBlenderName("a_b", new[] { "a.b", "a_b" }));
    }

    [Fact]
    public void Null_arguments_are_refused()
    {
        Assert.Throws<ArgumentNullException>(() => ModelNames.ToGodotName(null!));
        Assert.Throws<ArgumentNullException>(() => ModelNames.ToBlenderName(null!, new[] { "a" }));
        Assert.Throws<ArgumentNullException>(() => ModelNames.ToBlenderName("a", null!));
    }
}
