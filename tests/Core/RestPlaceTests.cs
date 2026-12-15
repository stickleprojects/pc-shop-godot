using System;
using Xunit;

namespace PcShop.Core.Tests;

public class RestPlaceTests
{
    private const int PlaceAndTake = 2; // one change announced for each of the two actions
    private const int OtherSpot = 1;

    [Fact]
    public void A_card_placed_rests_there_until_taken()
    {
        var restPlace = new RestPlace();
        var changes = 0;
        restPlace.Changed += () => changes++;
        Assert.Null(restPlace.TryPlace(Card.WorkingVga));
        Assert.Same(Card.WorkingVga, restPlace.At(0));
        Assert.Same(Card.WorkingVga, restPlace.TryTake(0));
        Assert.Null(restPlace.At(0));
        Assert.Equal(PlaceAndTake, changes);
    }

    [Fact]
    public void A_second_card_rests_on_the_next_place_and_both_stay()
    {
        var restPlace = new RestPlace();
        restPlace.TryPlace(Card.WorkingVga);
        Assert.Null(restPlace.TryPlace(Card.DeadVga));
        Assert.Same(Card.WorkingVga, restPlace.At(0));
        Assert.Same(Card.DeadVga, restPlace.At(OtherSpot));
        Assert.Equal(RestPlace.Spots, restPlace.Count);
    }

    [Fact]
    public void A_card_goes_to_the_place_asked_for_when_it_is_free_and_to_the_first_free_one_when_it_is_not()
    {
        var restPlace = new RestPlace();
        Assert.Null(restPlace.TryPlace(Card.DeadVga, OtherSpot, out var first));
        Assert.Equal(OtherSpot, first);
        Assert.Same(Card.DeadVga, restPlace.At(OtherSpot));
        Assert.Null(restPlace.TryPlace(Card.WorkingVga, OtherSpot, out var second));
        Assert.Equal(0, second);
        Assert.Same(Card.WorkingVga, restPlace.At(0));
    }

    [Fact]
    public void A_card_is_refused_when_every_place_is_taken_and_nothing_changes()
    {
        var restPlace = new RestPlace();
        restPlace.TryPlace(Card.WorkingVga);
        restPlace.TryPlace(Card.DeadVga);
        var changes = 0;
        restPlace.Changed += () => changes++;
        Assert.Equal(Refusal.BenchFull, restPlace.TryPlace(Card.WorkingVga));
        Assert.Equal(0, changes);
        Assert.Same(Card.WorkingVga, restPlace.At(0));
        Assert.Same(Card.DeadVga, restPlace.At(OtherSpot));
    }

    [Fact]
    public void Taking_from_an_empty_place_gives_nothing()
    {
        var restPlace = new RestPlace();
        var changes = 0;
        restPlace.Changed += () => changes++;
        Assert.Null(restPlace.TryTake(0));
        Assert.Null(restPlace.TryTake(OtherSpot));
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Taking_one_card_leaves_the_other_resting()
    {
        var restPlace = new RestPlace();
        restPlace.TryPlace(Card.WorkingVga);
        restPlace.TryPlace(Card.DeadVga);
        Assert.Same(Card.WorkingVga, restPlace.TryTake(0));
        Assert.Same(Card.DeadVga, restPlace.At(OtherSpot));
        Assert.Equal(1, restPlace.Count);
    }

    [Fact]
    public void A_place_that_does_not_exist_and_a_null_card_are_programming_errors()
    {
        var restPlace = new RestPlace();
        Assert.Throws<ArgumentNullException>(() => restPlace.TryPlace(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => restPlace.At(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => restPlace.At(RestPlace.Spots));
        Assert.Throws<ArgumentOutOfRangeException>(() => restPlace.TryTake(RestPlace.Spots));
    }
}
