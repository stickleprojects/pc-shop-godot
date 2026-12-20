using System;
using PcShop.Controller;
using Xunit;

namespace PcShop.Core.Tests;

public class PartPickingTests
{
    // How far from the case a hit is, in flush tolerances: well inside the tolerance, and well beyond it.
    private const double WellInside = 0.5;
    private const double WellOutside = 2;

    // The ids of the first and second parts, different from each other.
    private const int FirstId = 1;
    private const int SecondId = FirstId + 1;

    // Where the case is hit along the ray, in metres, and two other hits: further off, and behind it.
    private const double CaseDistance = 1.0;
    private const double FarDistance = CaseDistance * WellOutside;
    private const double BehindDistance = CaseDistance + ((FarDistance - CaseDistance) * WellInside);

    // Two hits flush with the case, that is closer than PartPicking.FlushTolerance: the nearer one wins.
    private const double FlushFar = CaseDistance + (PartPicking.FlushTolerance * WellInside);
    private const double FlushNear = CaseDistance + (PartPicking.FlushTolerance * NearShare);

    // How near to the case, as a share of the tolerance, the nearer of two flush hits is: nearer than WellInside.
    private const double NearShare = WellInside * WellInside;

    [Fact]
    public void Nothing_hit_picks_nothing()
    {
        Assert.Null(PartPicking.Choose(Array.Empty<PartHit>()));
    }

    [Fact]
    public void The_nearest_labelled_hit_wins()
    {
        var far = new PartHit(FirstId, FarDistance, "Far");
        var near = new PartHit(SecondId, CaseDistance, "Near");
        Assert.Same(near, PartPicking.Choose(new[] { far, near }));
    }

    [Fact]
    public void An_unnamed_part_in_front_hides_a_named_one_behind_it()
    {
        var body = new PartHit(FirstId, CaseDistance, null);
        var behind = new PartHit(SecondId, BehindDistance, "Back port");
        Assert.Null(PartPicking.Choose(new[] { behind, body }));
    }

    [Fact]
    public void A_named_part_flush_with_the_case_beats_the_case()
    {
        var body = new PartHit(FirstId, CaseDistance, null);
        var button = new PartHit(SecondId, CaseDistance + (PartPicking.FlushTolerance * WellInside), "Reset button");
        Assert.Same(button, PartPicking.Choose(new[] { body, button }));
    }

    [Fact]
    public void A_named_part_just_beyond_the_tolerance_does_not_beat_the_case()
    {
        var body = new PartHit(FirstId, CaseDistance, null);
        var button = new PartHit(SecondId, CaseDistance + (PartPicking.FlushTolerance * WellOutside), "Reset button");
        Assert.Null(PartPicking.Choose(new[] { body, button }));
    }

    [Fact]
    public void Of_several_flush_named_parts_the_nearest_wins()
    {
        var first = new PartHit(FirstId, FlushFar, "A");
        var second = new PartHit(SecondId, FlushNear, "B");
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
