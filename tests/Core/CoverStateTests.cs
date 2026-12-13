using System;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class CoverStateTests
{
    private const double Travel = 0.5;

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
    [InlineData(0.2)]
    [InlineData(-0.2)]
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
        cover.Drag(0.2, locked: false);
        Assert.Equal(CoverDragOutcome.Locked, cover.Drag(0.1, locked: true));
        Assert.Equal(0.2, cover.Position, 9);
    }

    [Fact]
    public void Without_screws_the_cover_follows_the_drag_along_its_rails()
    {
        var cover = new CoverState(Travel);
        var changes = 0;
        cover.Changed += () => changes++;
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(0.1, locked: false));
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(0.15, locked: false));
        Assert.Equal(0.25, cover.Position, 9);
        Assert.False(cover.IsClosed);
        Assert.False(cover.IsAside);
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(-0.05, locked: false));
        Assert.Equal(0.2, cover.Position, 9);
        Assert.Equal(3, changes);
    }

    [Fact]
    public void The_cover_cannot_be_pushed_past_closed()
    {
        var cover = new CoverState(Travel);
        Assert.Equal(CoverDragOutcome.None, cover.Drag(-0.1, locked: false));
        cover.Drag(0.1, locked: false);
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
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(0.4, locked: false));
        Assert.Equal(CoverDragOutcome.SetAside, cover.Drag(0.4, locked: false));
        Assert.True(cover.IsAside);
        Assert.False(cover.IsClosed);
        Assert.Equal(Travel, cover.Position);
    }

    [Fact]
    public void A_drag_that_overshoots_the_end_sets_it_aside_in_one_go()
    {
        var cover = new CoverState(Travel);
        Assert.Equal(CoverDragOutcome.SetAside, cover.Drag(5, locked: false));
        Assert.True(cover.IsAside);
    }

    [Fact]
    public void An_aside_cover_ignores_a_pull_further_away_and_comes_back_on_a_pull_towards_the_case()
    {
        var cover = new CoverState(Travel);
        cover.Drag(5, locked: false);
        Assert.Equal(CoverDragOutcome.None, cover.Drag(0.2, locked: false));
        Assert.True(cover.IsAside);

        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(-0.1, locked: false));
        Assert.False(cover.IsAside);
        Assert.Equal(0.4, cover.Position, 9);

        // all the way back: closed
        Assert.Equal(CoverDragOutcome.Moved, cover.Drag(-1, locked: false));
        Assert.True(cover.IsClosed);
    }

    [Fact]
    public void One_long_pull_from_aside_closes_the_cover_at_once()
    {
        var cover = new CoverState(Travel);
        cover.Drag(5, locked: false);
        cover.Drag(-5, locked: false);
        Assert.True(cover.IsClosed);
        Assert.Equal(0, cover.Position);
    }

    [Fact]
    public void An_aside_cover_stays_aside_while_a_screw_is_in()
    {
        var cover = new CoverState(Travel);
        cover.Drag(5, locked: false);
        Assert.Equal(CoverDragOutcome.Locked, cover.Drag(-0.3, locked: true));
        Assert.True(cover.IsAside);
    }
}
