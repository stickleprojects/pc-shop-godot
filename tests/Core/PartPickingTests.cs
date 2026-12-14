using System;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class PartPickingTests
{
    [Fact]
    public void Nothing_hit_picks_nothing()
    {
        Assert.Null(PartPicking.Choose(Array.Empty<PartHit>()));
    }

    [Fact]
    public void The_nearest_labelled_hit_wins()
    {
        var far = new PartHit(1, 2.0, "Far");
        var near = new PartHit(2, 1.0, "Near");
        Assert.Same(near, PartPicking.Choose(new[] { far, near }));
    }

    [Fact]
    public void An_unnamed_part_in_front_hides_a_named_one_behind_it()
    {
        var body = new PartHit(1, 1.0, null);
        var behind = new PartHit(2, 1.5, "Back port");
        Assert.Null(PartPicking.Choose(new[] { behind, body }));
    }

    [Fact]
    public void A_named_part_flush_with_the_case_beats_the_case()
    {
        var body = new PartHit(1, 1.0, null);
        var button = new PartHit(2, 1.0 + (PartPicking.FlushTolerance / 2), "Reset button");
        Assert.Same(button, PartPicking.Choose(new[] { body, button }));
    }

    [Fact]
    public void A_named_part_just_beyond_the_tolerance_does_not_beat_the_case()
    {
        var body = new PartHit(1, 1.0, null);
        var button = new PartHit(2, 1.0 + (PartPicking.FlushTolerance * 2), "Reset button");
        Assert.Null(PartPicking.Choose(new[] { body, button }));
    }

    [Fact]
    public void Of_several_flush_named_parts_the_nearest_wins()
    {
        var first = new PartHit(1, 1.0005, "A");
        var second = new PartHit(2, 1.0001, "B");
        Assert.Same(second, PartPicking.Choose(new[] { first, second }));
    }

    [Fact]
    public void A_null_list_is_refused()
    {
        Assert.Throws<ArgumentNullException>(() => PartPicking.Choose(null!));
    }

    [Theory]
    [InlineData(false, null, PickAction.Clear)]
    [InlineData(false, "Screw", PickAction.Clear)]
    [InlineData(true, null, PickAction.Pick)]
    [InlineData(true, "Screw", PickAction.Pinned)]
    public void Resolve_decides_what_a_refresh_does(bool free, string? pinned, PickAction expected)
    {
        Assert.Equal(expected, PartPicking.Resolve(free, pinned));
    }
}
