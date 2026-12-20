using System;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class CardCarryTests
{
    private const bool CoverOff = true;
    private const bool CoverOn = false;
    private const int LiftAndDrop = 2;
    private const int BoxedAround = 2; // the two working cards left either side of the dead one that was lifted
    private const double FarFromSlot = CardDrop.SlotReachMetres * 4;

    private static (Shop Shop, CardCarry Carry) Open()
    {
        var shop = TestMachines.Open(ShopTests.Shipped());
        shop.Machine.OpenChassis(); // the cards are moved with the cover off
        return (shop, new CardCarry(shop));
    }

    private static void UnscrewDead(Shop shop) => shop.Machine.Unscrew();

    [Fact]
    public void Dropping_over_the_bin_wins_then_the_box_then_a_near_slot_and_otherwise_it_is_elsewhere()
    {
        Assert.Equal(CardDropTarget.Bin, CardDrop.Choose(overBin: true, overBox: true, metresFromSlot: 0));
        Assert.Equal(CardDropTarget.Box, CardDrop.Choose(overBin: false, overBox: true, metresFromSlot: 0));
        Assert.Equal(CardDropTarget.Slot, CardDrop.Choose(overBin: false, overBox: false, metresFromSlot: CardDrop.SlotReachMetres));
        Assert.Equal(CardDropTarget.Elsewhere, CardDrop.Choose(overBin: false, overBox: false, metresFromSlot: FarFromSlot));
    }

    [Theory]
    [InlineData(CardOrigin.Slot, CardPlace.Box, false, true)]
    [InlineData(CardOrigin.Slot, CardPlace.Box, true, false)]
    [InlineData(CardOrigin.Slot, CardPlace.Slot, false, false)]
    [InlineData(CardOrigin.Slot, CardPlace.Bin, false, false)]
    [InlineData(CardOrigin.Slot, CardPlace.Rest, false, false)]
    [InlineData(CardOrigin.Rest, CardPlace.Box, false, false)]
    [InlineData(CardOrigin.Rest, CardPlace.Slot, false, false)]
    [InlineData(CardOrigin.Box, CardPlace.Box, false, false)]
    [InlineData(CardOrigin.Box, CardPlace.Slot, false, false)]
    [InlineData(CardOrigin.Box, CardPlace.Bin, false, false)]
    public void Only_a_card_pulled_from_the_slot_and_landed_unrefused_in_the_box_opens_the_look(CardOrigin origin, CardPlace now, bool refused, bool opens)
    {
        var result = new CardDropResult(now, refused ? Refusal.BracketScrewIn : null);
        Assert.Equal(opens, CardDrop.OpensLook(origin, result));
    }

    [Fact]
    public void A_card_in_a_slot_with_its_screw_in_is_not_lifted_and_stays_fitted()
    {
        var (shop, carry) = Open();
        Assert.Equal(Refusal.BracketScrewIn, carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector));
        Assert.Null(carry.Carried);
        Assert.Equal(SlotState.Fitted, shop.Machine.SlotState());
    }

    [Fact]
    public void Lifting_with_the_cover_on_or_the_power_on_is_refused_with_the_reason_and_the_card_stays()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        shop.Machine.CloseChassis();
        Assert.Equal(Refusal.CoverMustBeOff, carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector));
        shop.Machine.OpenChassis();
        shop.Machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector));
        Assert.Equal(SlotState.Seated, shop.Machine.SlotState());
        Assert.Null(carry.Carried);
    }

    [Fact]
    public void A_lifted_dead_card_dropped_on_the_bin_is_gone_and_the_slot_is_empty()
    {
        var (shop, carry) = Open();
        var dead = shop.Machine.SlotCard();
        UnscrewDead(shop);
        Assert.Null(carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector));
        Assert.Same(dead, carry.Carried);
        Assert.Equal(SlotState.Empty, shop.Machine.SlotState());
        var result = carry.Drop(CardDropTarget.Bin, TestMachines.CardConnector);
        Assert.Equal(new CardDropResult(CardPlace.Bin, null), result);
        Assert.Null(carry.Carried);
        Assert.Null(shop.RestPlace.Card);
    }

    [Fact]
    public void A_bought_card_is_lifted_off_the_rest_spot_and_fitted_in_the_empty_slot_but_not_yet_screwed()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector);
        carry.Drop(CardDropTarget.Bin, TestMachines.CardConnector);
        Assert.Null(shop.Stock.TryTake());
        Assert.Null(carry.TryLift(CardOrigin.Rest, TestMachines.CardConnector));
        Assert.Null(shop.RestPlace.Card);
        Assert.Equal(new CardDropResult(CardPlace.Slot, null), carry.Drop(CardDropTarget.Slot, TestMachines.CardConnector));
        Assert.Equal(SlotState.Seated, shop.Machine.SlotState());
        shop.Machine.PowerOn();
        shop.Machine.Advance(shop.Machine.Chassis.Motherboard.StartUpSeconds);
        Assert.True(shop.Machine.BootedSinceChange);
    }

    [Fact]
    public void Fitting_with_the_power_on_is_refused_and_the_card_goes_back_to_the_rest_spot()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector);
        carry.Drop(CardDropTarget.Bin, TestMachines.CardConnector);
        shop.Stock.TryTake();
        shop.Machine.PowerOn();
        carry.TryLift(CardOrigin.Rest, TestMachines.CardConnector);
        var result = carry.Drop(CardDropTarget.Slot, TestMachines.CardConnector);
        Assert.Equal(new CardDropResult(CardPlace.Rest, Refusal.PowerMustBeOff), result);
        Assert.Equal(SlotState.Empty, shop.Machine.SlotState());
        Assert.Same(Card.WorkingVga, shop.RestPlace.Card);
    }

    [Fact]
    public void Fitting_with_the_cover_on_is_refused_and_the_card_goes_back_to_the_rest_spot()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector);
        carry.Drop(CardDropTarget.Bin, TestMachines.CardConnector);
        shop.Stock.TryTake();
        shop.Machine.CloseChassis();
        carry.TryLift(CardOrigin.Rest, TestMachines.CardConnector);
        Assert.Equal(Refusal.CoverMustBeOff, carry.Drop(CardDropTarget.Slot, TestMachines.CardConnector).Refusal);
        Assert.Same(Card.WorkingVga, shop.RestPlace.Card);
    }

    [Fact]
    public void A_card_dropped_on_a_taken_slot_goes_back_to_the_rest_spot()
    {
        var (shop, carry) = Open();
        var dead = shop.Machine.SlotCard();
        shop.Stock.TryTake();
        carry.TryLift(CardOrigin.Rest, TestMachines.CardConnector);
        var result = carry.Drop(CardDropTarget.Slot, TestMachines.CardConnector);
        Assert.Equal(new CardDropResult(CardPlace.Rest, Refusal.SlotTaken), result);
        Assert.Same(dead, shop.Machine.SlotCard());
    }

    [Fact]
    public void A_card_lifted_from_the_slot_and_dropped_elsewhere_goes_to_the_box_and_not_the_rest_place()
    {
        var (shop, carry) = Open();
        var dead = shop.Machine.SlotCard();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector);
        Assert.Equal(new CardDropResult(CardPlace.Box, null), carry.Drop(CardDropTarget.Elsewhere, TestMachines.CardConnector));
        Assert.Same(dead, shop.Box.At(0));
        Assert.Null(shop.RestPlace.Card);
    }

    [Fact]
    public void A_card_dropped_over_the_box_goes_into_it_whatever_it_came_from()
    {
        var (shop, carry) = Open();
        shop.Stock.TryTake();
        carry.TryLift(CardOrigin.Rest, TestMachines.CardConnector);
        Assert.Equal(new CardDropResult(CardPlace.Box, null), carry.Drop(CardDropTarget.Box, TestMachines.CardConnector));
        Assert.Same(Card.WorkingVga, shop.Box.At(0));
        Assert.Null(shop.RestPlace.Card);
    }

    [Fact]
    public void A_card_from_the_rest_place_dropped_elsewhere_goes_back_to_the_rest_place()
    {
        var (shop, carry) = Open();
        shop.Stock.TryTake();
        carry.TryLift(CardOrigin.Rest, TestMachines.CardConnector);
        Assert.Equal(new CardDropResult(CardPlace.Rest, null), carry.Drop(CardDropTarget.Elsewhere, TestMachines.CardConnector));
        Assert.Same(Card.WorkingVga, shop.RestPlace.Card);
        Assert.Equal(0, shop.Box.Count);
    }

    [Fact]
    public void A_card_lifted_from_the_box_leaves_it_and_is_found_by_position_not_by_equality()
    {
        var (shop, carry) = Open();
        shop.Box.Put(Card.WorkingVga);
        shop.Box.Put(Card.DeadVga);
        shop.Box.Put(Card.WorkingVga);
        Assert.Null(carry.TryLift(CardOrigin.Box, TestMachines.CardConnector, index: 1));
        Assert.Same(Card.DeadVga, carry.Carried);
        Assert.Equal(1, carry.FromIndex);
        Assert.Equal(BoxedAround, shop.Box.Count);
        Assert.Same(Card.WorkingVga, shop.Box.At(0));
        Assert.Same(Card.WorkingVga, shop.Box.At(1));
    }

    [Fact]
    public void A_card_lifted_from_the_box_and_dropped_elsewhere_goes_back_into_the_box()
    {
        var (shop, carry) = Open();
        shop.Box.Put(Card.DeadVga);
        carry.TryLift(CardOrigin.Box, TestMachines.CardConnector);
        Assert.Equal(new CardDropResult(CardPlace.Box, null), carry.Drop(CardDropTarget.Elsewhere, TestMachines.CardConnector));
        Assert.Equal(1, shop.Box.Count);
    }

    [Fact]
    public void A_card_lifted_from_the_box_is_fitted_in_the_empty_slot_and_the_box_is_empty()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector);
        carry.Drop(CardDropTarget.Box, TestMachines.CardConnector);
        shop.Box.Put(Card.WorkingVga);
        carry.TryLift(CardOrigin.Box, TestMachines.CardConnector, index: 1);
        Assert.Equal(new CardDropResult(CardPlace.Slot, null), carry.Drop(CardDropTarget.Slot, TestMachines.CardConnector));
        Assert.Same(Card.WorkingVga, shop.Machine.SlotCard());
        Assert.Equal(1, shop.Box.Count);
    }

    [Fact]
    public void A_card_lifted_from_the_box_goes_back_into_it_when_its_drop_on_the_slot_is_refused()
    {
        var (shop, carry) = Open();
        shop.Box.Put(Card.WorkingVga);
        carry.TryLift(CardOrigin.Box, TestMachines.CardConnector);
        var result = carry.Drop(CardDropTarget.Slot, TestMachines.CardConnector);
        Assert.Equal(new CardDropResult(CardPlace.Box, Refusal.SlotTaken), result);
        Assert.Same(Card.WorkingVga, shop.Box.At(0));
    }

    [Fact]
    public void A_card_lifted_from_the_box_and_dropped_on_the_bin_is_gone()
    {
        var (shop, carry) = Open();
        shop.Box.Put(Card.DeadVga);
        carry.TryLift(CardOrigin.Box, TestMachines.CardConnector);
        Assert.Equal(new CardDropResult(CardPlace.Bin, null), carry.Drop(CardDropTarget.Bin, TestMachines.CardConnector));
        Assert.Equal(0, shop.Box.Count);
    }

    [Fact]
    public void A_part_of_the_box_that_is_not_a_card_cannot_be_lifted()
    {
        var (shop, carry) = Open();
        shop.Box.Put(new NotACard());
        Assert.Throws<InvalidOperationException>(() => carry.TryLift(CardOrigin.Box, TestMachines.CardConnector));
        Assert.Equal(1, shop.Box.Count);
    }

    private sealed class NotACard : IPart
    {
    }

    [Fact]
    public void A_second_lift_while_carrying_is_refused()
    {
        var (shop, carry) = Open();
        shop.Stock.TryTake();
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector);
        Assert.Equal(Refusal.PutOtherCardDown, carry.TryLift(CardOrigin.Rest, TestMachines.CardConnector));
    }

    [Fact]
    public void Lifting_from_an_empty_rest_spot_or_dropping_with_nothing_carried_is_a_programming_error()
    {
        var (_, carry) = Open();
        Assert.Throws<InvalidOperationException>(() => carry.TryLift(CardOrigin.Rest, TestMachines.CardConnector));
        Assert.Throws<ArgumentOutOfRangeException>(() => carry.TryLift(CardOrigin.Box, TestMachines.CardConnector));
        Assert.Throws<InvalidOperationException>(() => carry.Drop(CardDropTarget.Bin, TestMachines.CardConnector));
        Assert.Throws<ArgumentNullException>(() => new CardCarry(null!));
    }

    // The slot's own guards judge the put-back too: with the cover back on, the card cannot return and goes to the box.
    [Fact]
    public void A_card_from_the_slot_whose_put_back_is_refused_too_goes_to_the_box()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        var dead = shop.Machine.SlotCard();
        carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector);
        shop.Machine.CloseChassis();
        Assert.Equal(new CardDropResult(CardPlace.Box, Refusal.CoverMustBeOff), carry.Drop(CardDropTarget.Slot, TestMachines.CardConnector));
        Assert.Null(shop.Machine.SlotCard());
        Assert.Same(dead, shop.Box.At(0));
    }

    // AC6: a card goes back into the slot only through the machine's guarded fit.
    [Fact]
    public void A_card_from_a_slot_taken_in_the_meantime_goes_to_the_box()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        var dead = shop.Machine.SlotCard();
        carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector);
        Assert.Null(shop.Machine.TryFit(TestMachines.CardConnector, Card.WorkingVga));
        Assert.Equal(new CardDropResult(CardPlace.Box, Refusal.SlotTaken), carry.Drop(CardDropTarget.Slot, TestMachines.CardConnector));
        Assert.Same(dead, shop.Box.At(0));
    }

    [Fact]
    public void The_carry_announces_each_lift_and_drop()
    {
        var (shop, carry) = Open();
        var changes = 0;
        carry.Changed += () => changes++;
        UnscrewDead(shop);
        carry.TryLift(CardOrigin.Slot, TestMachines.CardConnector);
        carry.Drop(CardDropTarget.Bin, TestMachines.CardConnector);
        Assert.Equal(LiftAndDrop, changes);
    }
}
