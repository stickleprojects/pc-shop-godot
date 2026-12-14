using System;
using Xunit;

namespace PcShop.Core.Tests;

public class HandTests
{
    private const int PlaceAndTake = 2; // one change announced for each of the two actions
    private const int OtherSpot = 1;

    [Fact]
    public void A_card_placed_rests_there_until_taken()
    {
        var hand = new Hand();
        var changes = 0;
        hand.Changed += () => changes++;
        Assert.Null(hand.TryPlace(Card.WorkingVga));
        Assert.Same(Card.WorkingVga, hand.At(0));
        Assert.Same(Card.WorkingVga, hand.TryTake(0));
        Assert.Null(hand.At(0));
        Assert.Equal(PlaceAndTake, changes);
    }

    [Fact]
    public void A_second_card_rests_on_the_next_place_and_both_stay()
    {
        var hand = new Hand();
        hand.TryPlace(Card.WorkingVga);
        Assert.Null(hand.TryPlace(Card.DeadVga));
        Assert.Same(Card.WorkingVga, hand.At(0));
        Assert.Same(Card.DeadVga, hand.At(OtherSpot));
        Assert.Equal(Hand.Spots, hand.Count);
    }

    [Fact]
    public void A_card_goes_to_the_place_asked_for_when_it_is_free_and_to_the_first_free_one_when_it_is_not()
    {
        var hand = new Hand();
        Assert.Null(hand.TryPlace(Card.DeadVga, OtherSpot, out var first));
        Assert.Equal(OtherSpot, first);
        Assert.Same(Card.DeadVga, hand.At(OtherSpot));
        Assert.Null(hand.TryPlace(Card.WorkingVga, OtherSpot, out var second));
        Assert.Equal(0, second);
        Assert.Same(Card.WorkingVga, hand.At(0));
    }

    [Fact]
    public void A_card_is_refused_when_every_place_is_taken_and_nothing_changes()
    {
        var hand = new Hand();
        hand.TryPlace(Card.WorkingVga);
        hand.TryPlace(Card.DeadVga);
        var changes = 0;
        hand.Changed += () => changes++;
        Assert.Equal(Refusal.BenchFull, hand.TryPlace(Card.WorkingVga));
        Assert.Equal(0, changes);
        Assert.Same(Card.WorkingVga, hand.At(0));
        Assert.Same(Card.DeadVga, hand.At(OtherSpot));
    }

    [Fact]
    public void Taking_from_an_empty_place_gives_nothing()
    {
        var hand = new Hand();
        var changes = 0;
        hand.Changed += () => changes++;
        Assert.Null(hand.TryTake(0));
        Assert.Null(hand.TryTake(OtherSpot));
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Taking_one_card_leaves_the_other_resting()
    {
        var hand = new Hand();
        hand.TryPlace(Card.WorkingVga);
        hand.TryPlace(Card.DeadVga);
        Assert.Same(Card.WorkingVga, hand.TryTake(0));
        Assert.Same(Card.DeadVga, hand.At(OtherSpot));
        Assert.Equal(1, hand.Count);
    }

    [Fact]
    public void A_place_that_does_not_exist_and_a_null_card_are_programming_errors()
    {
        var hand = new Hand();
        Assert.Throws<ArgumentNullException>(() => hand.TryPlace(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => hand.At(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => hand.At(Hand.Spots));
        Assert.Throws<ArgumentOutOfRangeException>(() => hand.TryTake(Hand.Spots));
    }
}
