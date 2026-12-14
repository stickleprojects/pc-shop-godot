using System;
using Xunit;

namespace PcShop.Core.Tests;

public class HandTests
{
    private const int PlaceAndTake = 2; // one change announced for each of the two actions
    [Fact]
    public void A_card_placed_rests_there_until_taken()
    {
        var hand = new Hand();
        var changes = 0;
        hand.Changed += () => changes++;
        Assert.Null(hand.TryPlace(Card.WorkingVga));
        Assert.Same(Card.WorkingVga, hand.Held);
        Assert.Same(Card.WorkingVga, hand.TryTake());
        Assert.Null(hand.Held);
        Assert.Equal(PlaceAndTake, changes);
    }

    [Fact]
    public void A_second_card_is_refused_and_the_first_stays()
    {
        var hand = new Hand();
        hand.TryPlace(Card.WorkingVga);
        Assert.Equal(Refusal.PutOtherCardDown, hand.TryPlace(Card.DeadVga));
        Assert.Same(Card.WorkingVga, hand.Held);
    }

    [Fact]
    public void Taking_from_an_empty_rest_spot_gives_nothing()
    {
        var hand = new Hand();
        var changes = 0;
        hand.Changed += () => changes++;
        Assert.Null(hand.TryTake());
        Assert.Equal(0, changes);
    }

    [Fact]
    public void A_null_card_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => new Hand().TryPlace(null!));
    }
}
