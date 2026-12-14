using System;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class PartPickingTests
{
    // How far from the case a hit is, in tolerances: well inside the flush tolerance, and just beyond it.
    private const double WellInside = 0.5;
    private const double WellOutside = 2;

    // The second part's id; the first is 1.
    private const int SecondId = 2;

    // Distances of hits along the ray, in metres, from the case's 1.0: further off, and behind it.
    private const double FarDistance = 2.0;
    private const double BehindDistance = 1.5;

    // Two hits flush with the case's 1.0, that is closer than PartPicking.FlushTolerance: the nearer one wins.
    private const double FlushFar = 1.0005;
    private const double FlushNear = 1.0001;

    [Fact]
    public void Nothing_hit_picks_nothing()
    {
        Assert.Null(PartPicking.Choose(Array.Empty<PartHit>()));
    }

    [Fact]
    public void The_nearest_labelled_hit_wins()
    {
        var far = new PartHit(1, FarDistance, "Far");
        var near = new PartHit(SecondId, 1.0, "Near");
        Assert.Same(near, PartPicking.Choose(new[] { far, near }));
    }

    [Fact]
    public void An_unnamed_part_in_front_hides_a_named_one_behind_it()
    {
        var body = new PartHit(1, 1.0, null);
        var behind = new PartHit(SecondId, BehindDistance, "Back port");
        Assert.Null(PartPicking.Choose(new[] { behind, body }));
    }

    [Fact]
    public void A_named_part_flush_with_the_case_beats_the_case()
    {
        var body = new PartHit(1, 1.0, null);
        var button = new PartHit(SecondId, 1.0 + (PartPicking.FlushTolerance * WellInside), "Reset button");
        Assert.Same(button, PartPicking.Choose(new[] { body, button }));
    }

    [Fact]
    public void A_named_part_just_beyond_the_tolerance_does_not_beat_the_case()
    {
        var body = new PartHit(1, 1.0, null);
        var button = new PartHit(SecondId, 1.0 + (PartPicking.FlushTolerance * WellOutside), "Reset button");
        Assert.Null(PartPicking.Choose(new[] { body, button }));
    }

    [Fact]
    public void Of_several_flush_named_parts_the_nearest_wins()
    {
        var first = new PartHit(1, FlushFar, "A");
        var second = new PartHit(SecondId, FlushNear, "B");
        Assert.Same(second, PartPicking.Choose(new[] { first, second }));
    }

    [Fact]
    public void A_null_list_is_refused()
    {
        Assert.Throws<ArgumentNullException>(() => PartPicking.Choose(null!));
    }
}
