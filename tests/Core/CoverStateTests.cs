using System;
using PcShop.Core.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

public class CoverStateTests
{
    private const double Travel = 0.5;

    // Pulls along the rails, in metres, each a part of the travel (so short of the end) unless a test says otherwise.
    private const double PartWay = Travel * 0.4;
    private const double SmallPull = Travel * 0.2;
    private const double MiddlePull = Travel * 0.3;
    private const double PushBack = Travel * 0.1;
    private const double PullBackWhileLocked = Travel * 0.6;

    // Most of the travel: short of the end, but a second pull of the same size goes past it.
    private const double AlmostToEnd = Travel * 0.8;

    // Many times the travel, to show a pull past the end of the rails is cut off there.
    private const double FarPastEnd = Travel * 10;

    // The number of drags in the test that counts the Changed events: one for each.
    private const int DragsMade = 3;

    [Fact]
    public void A_new_cover_is_closed_on_its_rails()
    {
        var cover = new CoverState(Travel);
        Assert.True(cover.IsClosed);
        Assert.False(cover.IsAside);
        Assert.Equal(0, cover.Position);
        Assert.Equal(Travel, cover.Travel);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_travel_that_is_not_a_positive_distance_is_refused(double travel)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CoverState(travel));
    }

    [Theory]
    [InlineData(PartWay)]
    [InlineData(-PartWay)]
    [InlineData(0)]
    public void While_a_screw_is_in_the_cover_does_not_move(double metres)
    {
        var cover = new CoverState(Travel);
        Assert.Equal(CoverDragOutcome.Locked, cover.Drag(metres, locked: true));
        Assert.Equal(0, cover.Position);
        Assert.True(cover.IsClosed);
    }

    [Fact]
    public void A_locked_cover_stays_where_it_is_even_part_way_along_its_rails()
    {
        var cover = new CoverState(Travel);
        cover.Drag(PartWay, locked: false);
        Assert.Equal(CoverDragOutcome.Locked, cover.Drag(SmallPull, locked: true));
        Assert.Equal(PartWay, cover.Position, TestValues.TightPrecision);
    }

    [Fact]
    public void Without_screws_the_cover_follows_the_drag_along_its_rails()
    {
        var cover = new CoverState(Travel);
        var changes = 0;
        cover.Changed += () => changes++;
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(SmallPull, locked: false));
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(MiddlePull, locked: false));
        Assert.Equal(SmallPull + MiddlePull, cover.Position, TestValues.TightPrecision);
        Assert.False(cover.IsClosed);
        Assert.False(cover.IsAside);
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(-PushBack, locked: false));
        Assert.Equal(SmallPull + MiddlePull - PushBack, cover.Position, TestValues.TightPrecision);
        Assert.Equal(DragsMade, changes);
    }

    [Fact]
    public void The_cover_cannot_be_pushed_past_closed()
    {
        var cover = new CoverState(Travel);
        Assert.Equal(CoverDragOutcome.None, cover.Drag(-SmallPull, locked: false));
        cover.Drag(SmallPull, locked: false);
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(-1, locked: false));
        Assert.Equal(0, cover.Position);
        Assert.True(cover.IsClosed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(double.NaN)]
    public void A_drag_that_does_not_move_does_nothing(double metres)
    {
        var cover = new CoverState(Travel);
        var changes = 0;
        cover.Changed += () => changes++;
        Assert.Equal(CoverDragOutcome.None, cover.Drag(metres, locked: false));
        Assert.Equal(0, changes);
    }

    [Fact]
    public void A_drag_to_the_end_of_the_rails_sets_the_cover_aside()
    {
        var cover = new CoverState(Travel);
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(AlmostToEnd, locked: false));
        Assert.Equal(CoverDragOutcome.SetAside, cover.Drag(AlmostToEnd, locked: false));
        Assert.True(cover.IsAside);
        Assert.False(cover.IsClosed);
        Assert.Equal(Travel, cover.Position);
    }

    [Fact]
    public void A_drag_that_overshoots_the_end_sets_it_aside_in_one_go()
    {
        var cover = new CoverState(Travel);
        Assert.Equal(CoverDragOutcome.SetAside, cover.Drag(FarPastEnd, locked: false));
        Assert.True(cover.IsAside);
    }

    [Fact]
    public void An_aside_cover_ignores_a_pull_further_away_and_comes_back_on_a_pull_towards_the_case()
    {
        var cover = new CoverState(Travel);
        cover.Drag(FarPastEnd, locked: false);
        Assert.Equal(CoverDragOutcome.None, cover.Drag(PartWay, locked: false));
        Assert.True(cover.IsAside);

        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(-SmallPull, locked: false));
        Assert.False(cover.IsAside);
        Assert.Equal(Travel - SmallPull, cover.Position, TestValues.TightPrecision);

        // all the way back: closed
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(-1, locked: false));
        Assert.True(cover.IsClosed);
    }

    [Fact]
    public void One_long_pull_from_aside_closes_the_cover_at_once()
    {
        var cover = new CoverState(Travel);
        cover.Drag(FarPastEnd, locked: false);
        cover.Drag(-FarPastEnd, locked: false);
        Assert.True(cover.IsClosed);
        Assert.Equal(0, cover.Position);
    }

    [Fact]
    public void An_aside_cover_stays_aside_while_a_screw_is_in()
    {
        var cover = new CoverState(Travel);
        cover.Drag(FarPastEnd, locked: false);
        Assert.Equal(CoverDragOutcome.Locked, cover.Drag(-PullBackWhileLocked, locked: true));
        Assert.True(cover.IsAside);
    }

    [Fact]
    public void The_cover_is_off_when_slid_to_the_end_of_its_rails_or_set_aside_and_not_before()
    {
        var cover = new CoverState(Travel);
        Assert.False(cover.IsOff);
        cover.Drag(PartWay, locked: false);
        Assert.False(cover.IsOff);
        cover.Drag(Travel, locked: false);
        Assert.True(cover.IsOff);
        cover.Drag(FarPastEnd, locked: false);
        Assert.True(cover.IsOff);
    }
}
