using System;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class RestPlaceTests
{
    private const int PlaceAndTake = 2; // one change announced for each of the two actions

    [Fact]
    public void A_card_placed_rests_there_until_taken()
    {
        var restPlace = new RestPlace();
        var changes = 0;
        restPlace.Changed += () => changes++;
        Assert.Null(restPlace.TryPlace(Card.WorkingVga));
        Assert.Same(Card.WorkingVga, restPlace.Card);
        Assert.Same(Card.WorkingVga, restPlace.TryTake());
        Assert.Null(restPlace.Card);
        Assert.Equal(PlaceAndTake, changes);
    }

    [Fact]
    public void A_second_card_is_refused_while_one_rests_and_nothing_changes()
    {
        var restPlace = new RestPlace();
        restPlace.TryPlace(Card.WorkingVga);
        var changes = 0;
        restPlace.Changed += () => changes++;
        Assert.Equal(Refusal.BenchFull, restPlace.TryPlace(Card.DeadVga));
        Assert.Equal(0, changes);
        Assert.Same(Card.WorkingVga, restPlace.Card);
    }

    [Fact]
    public void Taking_from_an_empty_place_gives_nothing_and_announces_nothing()
    {
        var restPlace = new RestPlace();
        var changes = 0;
        restPlace.Changed += () => changes++;
        Assert.Null(restPlace.TryTake());
        Assert.Equal(0, changes);
    }

    [Fact]
    public void A_place_is_free_again_after_its_card_is_taken()
    {
        var restPlace = new RestPlace();
        restPlace.TryPlace(Card.WorkingVga);
        restPlace.TryTake();
        Assert.Null(restPlace.TryPlace(Card.DeadVga));
        Assert.Same(Card.DeadVga, restPlace.Card);
    }

    [Fact]
    public void A_null_card_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => new RestPlace().TryPlace(null!));
    }
}
