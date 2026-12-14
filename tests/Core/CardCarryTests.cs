using System;
using Xunit;

namespace PcShop.Core.Tests;

public class CardCarryTests
{
    private const bool CoverOff = true;
    private const bool CoverOn = false;
    private const int LiftAndDrop = 2;
    private const double FarFromSlot = CardDrop.SlotReachMetres * 4;

    private static (Shop Shop, CardCarry Carry) Open()
    {
        var shop = Shop.Open(ShopTests.Shipped());
        return (shop, new CardCarry(shop));
    }

    private static void UnscrewDead(Shop shop) => Assert.Null(shop.Machine.TryUnscrew(CoverOff));

    [Fact]
    public void Dropping_over_the_bin_wins_over_the_slot_and_a_near_slot_wins_over_the_bench()
    {
        Assert.Equal(CardDropTarget.Bin, CardDrop.Choose(overBin: true, metresFromSlot: 0));
        Assert.Equal(CardDropTarget.Slot, CardDrop.Choose(overBin: false, metresFromSlot: CardDrop.SlotReachMetres));
        Assert.Equal(CardDropTarget.Elsewhere, CardDrop.Choose(overBin: false, metresFromSlot: FarFromSlot));
    }

    [Fact]
    public void A_card_in_a_slot_with_its_screw_in_is_not_lifted_and_stays_fitted()
    {
        var (shop, carry) = Open();
        Assert.Equal(Refusal.BracketScrewIn, carry.TryLift(CardOrigin.Slot, CoverOff));
        Assert.Null(carry.Carried);
        Assert.Equal(SlotState.Fitted, shop.Machine.Slot.State);
    }

    [Fact]
    public void Lifting_with_the_cover_on_or_the_power_on_is_refused_with_the_reason_and_the_card_stays()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        Assert.Equal(Refusal.CoverMustBeOff, carry.TryLift(CardOrigin.Slot, CoverOn));
        shop.Machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, carry.TryLift(CardOrigin.Slot, CoverOff));
        Assert.Equal(SlotState.Seated, shop.Machine.Slot.State);
        Assert.Null(carry.Carried);
    }

    [Fact]
    public void A_lifted_dead_card_dropped_on_the_bin_is_gone_and_the_slot_is_empty()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        Assert.Null(carry.TryLift(CardOrigin.Slot, CoverOff));
        Assert.Same(Card.DeadVga, carry.Carried);
        Assert.Equal(SlotState.Empty, shop.Machine.Slot.State);
        var result = carry.Drop(CardDropTarget.Bin, CoverOff);
        Assert.Equal(new CardDropResult(CardPlace.Bin, null), result);
        Assert.Null(carry.Carried);
        Assert.Null(shop.Hand.Held);
    }

    [Fact]
    public void A_bought_card_is_lifted_off_the_rest_spot_and_fitted_in_the_empty_slot_but_not_yet_screwed()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, CoverOff);
        carry.Drop(CardDropTarget.Bin, CoverOff);
        Assert.Null(shop.Stock.TryTake());
        Assert.Null(carry.TryLift(CardOrigin.Rest, CoverOff));
        Assert.Null(shop.Hand.Held);
        Assert.Equal(new CardDropResult(CardPlace.Slot, null), carry.Drop(CardDropTarget.Slot, CoverOff));
        Assert.Equal(SlotState.Seated, shop.Machine.Slot.State);
        shop.Machine.PowerOn();
        Assert.False(shop.Machine.BootedSinceChange);
    }

    [Fact]
    public void Fitting_with_the_power_on_is_refused_and_the_card_goes_back_to_the_rest_spot()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, CoverOff);
        carry.Drop(CardDropTarget.Bin, CoverOff);
        shop.Stock.TryTake();
        shop.Machine.PowerOn();
        carry.TryLift(CardOrigin.Rest, CoverOff);
        var result = carry.Drop(CardDropTarget.Slot, CoverOff);
        Assert.Equal(new CardDropResult(CardPlace.Rest, Refusal.PowerMustBeOff), result);
        Assert.Equal(SlotState.Empty, shop.Machine.Slot.State);
        Assert.Same(Card.WorkingVga, shop.Hand.Held);
    }

    [Fact]
    public void Fitting_with_the_cover_on_is_refused_and_the_card_goes_back_to_the_rest_spot()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, CoverOff);
        carry.Drop(CardDropTarget.Bin, CoverOff);
        shop.Stock.TryTake();
        carry.TryLift(CardOrigin.Rest, CoverOn);
        Assert.Equal(Refusal.CoverMustBeOff, carry.Drop(CardDropTarget.Slot, CoverOn).Refusal);
        Assert.Same(Card.WorkingVga, shop.Hand.Held);
    }

    [Fact]
    public void A_card_dropped_on_a_taken_slot_goes_back_to_the_rest_spot()
    {
        var (shop, carry) = Open();
        shop.Stock.TryTake();
        carry.TryLift(CardOrigin.Rest, CoverOff);
        var result = carry.Drop(CardDropTarget.Slot, CoverOff);
        Assert.Equal(new CardDropResult(CardPlace.Rest, Refusal.SlotTaken), result);
        Assert.Same(Card.DeadVga, shop.Machine.Slot.Card);
    }

    [Fact]
    public void A_card_lifted_from_the_slot_and_dropped_on_the_bench_rests_there()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, CoverOff);
        Assert.Equal(new CardDropResult(CardPlace.Rest, null), carry.Drop(CardDropTarget.Elsewhere, CoverOff));
        Assert.Same(Card.DeadVga, shop.Hand.Held);
    }

    [Fact]
    public void A_card_lifted_from_the_slot_with_another_resting_goes_back_to_the_slot_when_dropped_on_the_bench()
    {
        var (shop, carry) = Open();
        shop.Stock.TryTake();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, CoverOff);
        var result = carry.Drop(CardDropTarget.Elsewhere, CoverOff);
        Assert.Equal(new CardDropResult(CardPlace.Slot, Refusal.PutOtherCardDown), result);
        Assert.Same(Card.DeadVga, shop.Machine.Slot.Card);
        Assert.Same(Card.WorkingVga, shop.Hand.Held);
    }

    [Fact]
    public void A_second_lift_while_carrying_is_refused()
    {
        var (shop, carry) = Open();
        shop.Stock.TryTake();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, CoverOff);
        Assert.Equal(Refusal.PutOtherCardDown, carry.TryLift(CardOrigin.Rest, CoverOff));
    }

    [Fact]
    public void Lifting_from_an_empty_rest_spot_or_dropping_with_nothing_carried_is_a_programming_error()
    {
        var (_, carry) = Open();
        Assert.Throws<InvalidOperationException>(() => carry.TryLift(CardOrigin.Rest, CoverOff));
        Assert.Throws<InvalidOperationException>(() => carry.Drop(CardDropTarget.Bin, CoverOff));
        Assert.Throws<ArgumentNullException>(() => new CardCarry(null!));
    }

    [Fact]
    public void The_carry_announces_each_lift_and_drop()
    {
        var (shop, carry) = Open();
        var changes = 0;
        carry.Changed += () => changes++;
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, CoverOff);
        carry.Drop(CardDropTarget.Bin, CoverOff);
        Assert.Equal(LiftAndDrop, changes);
    }
}
