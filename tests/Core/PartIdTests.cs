using System;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class PartIdTests
{
    [Theory]
    [InlineData("base/hard-disk/hd40")]
    [InlineData("base/case/at-desktop")]
    [InlineData("test/fan/f80")]
    [InlineData("a1/b2/c3")]
    public void A_library_a_kind_and_a_model_make_a_part_id(string id)
    {
        Assert.Null(PartId.Problem(id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("hd40")]
    [InlineData("base/hd40")]
    [InlineData("base/hard-disk/hd40/extra")]
    [InlineData("base//hd40")]
    [InlineData("Base/hard-disk/hd40")]
    [InlineData("base/hard disk/hd40")]
    [InlineData("base/hard_disk/hd40")]
    [InlineData("base/-hard-disk/hd40")]
    [InlineData("base/hard-disk-/hd40")]
    [InlineData("base/hard--disk/hd40")]
    [InlineData("base\\hard-disk\\hd40")]
    [InlineData("../hard-disk/hd40")]
    public void Anything_else_is_refused_and_the_error_says_what_an_id_is(string id)
    {
        var problem = PartId.Problem(id);
        Assert.NotNull(problem);
        Assert.Contains("<library>/<kind>/<model>", problem, StringComparison.Ordinal);
        Assert.Contains($"'{id}'", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void The_kind_is_the_middle_name_of_a_valid_id()
    {
        Assert.Equal("hard-disk", PartId.KindOf("base/hard-disk/hd40"));
        Assert.Throws<ArgumentException>(() => PartId.KindOf("hd40"));
    }

    [Fact]
    public void A_null_id_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => PartId.Problem(null!));
        Assert.Throws<ArgumentNullException>(() => PartId.KindOf(null!));
    }
}
