using System;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class PartCarryTests
{
    private const bool CoverOff = true;
    private const bool CoverOn = false;
    private const int LiftAndDrop = 2;
    private const int BoxedAround = 2; // the two working cards left either side of the dead one that was lifted
    private const double FarFromSlot = CarryDrop.SlotReachMetres * 4;

    private static (Shop Shop, PartCarry Carry) Open()
    {
        var shop = TestMachines.Open(ShopTests.Shipped());
        shop.Machine.OpenChassis(); // the cards are moved with the cover off
        return (shop, new PartCarry(shop));
    }

    private static readonly Place SlotPlace = Chassis.Chassis.IsaPlace(TestMachines.CardConnector);

    // Lifts from where the test says; a part of the box is found by its id, the one at the position the test names.
    private static Refusal? Lift(Shop shop, PartCarry carry, CarryOrigin from, int index = 0) => from switch
    {
        CarryOrigin.Slot => carry.TryLiftFromMachine(SlotPlace),
        CarryOrigin.Rest => carry.TryLiftFromRest(),
        _ => carry.TryLiftFromBox(shop.Box.At(index).Unit),
    };

    private static void UnscrewDead(Shop shop) => shop.Machine.Unscrew();

    [Fact]
    public void Dropping_over_the_bin_wins_then_the_box_then_a_near_slot_and_otherwise_it_is_elsewhere()
    {
        Assert.Equal(CarryTarget.Bin, CarryDrop.Choose(overBin: true, overBox: true, metresFromSlot: 0));
        Assert.Equal(CarryTarget.Box, CarryDrop.Choose(overBin: false, overBox: true, metresFromSlot: 0));
        Assert.Equal(CarryTarget.Slot, CarryDrop.Choose(overBin: false, overBox: false, metresFromSlot: CarryDrop.SlotReachMetres));
        Assert.Equal(CarryTarget.Elsewhere, CarryDrop.Choose(overBin: false, overBox: false, metresFromSlot: FarFromSlot));
    }

    [Theory]
    [InlineData(CarryOrigin.Slot, CarryPlace.Box, false, true)]
    [InlineData(CarryOrigin.Slot, CarryPlace.Box, true, false)]
    [InlineData(CarryOrigin.Slot, CarryPlace.Slot, false, false)]
    [InlineData(CarryOrigin.Slot, CarryPlace.Bin, false, false)]
    [InlineData(CarryOrigin.Slot, CarryPlace.Rest, false, false)]
    [InlineData(CarryOrigin.Rest, CarryPlace.Box, false, false)]
    [InlineData(CarryOrigin.Rest, CarryPlace.Slot, false, false)]
    [InlineData(CarryOrigin.Box, CarryPlace.Box, false, false)]
    [InlineData(CarryOrigin.Box, CarryPlace.Slot, false, false)]
    [InlineData(CarryOrigin.Box, CarryPlace.Bin, false, false)]
    public void Only_a_card_pulled_from_the_slot_and_landed_unrefused_in_the_box_opens_the_look(CarryOrigin origin, CarryPlace now, bool refused, bool opens)
    {
        var result = new CarryResult(now, refused ? Refusal.BracketScrewIn : null);
        Assert.Equal(opens, CarryDrop.OpensLook(origin, result));
    }

    [Fact]
    public void A_card_in_a_slot_with_its_screw_in_is_not_lifted_and_stays_fitted()
    {
        var (shop, carry) = Open();
        Assert.Equal(Refusal.BracketScrewIn, Lift(shop, carry, CarryOrigin.Slot));
        Assert.Null(carry.Carried);
        Assert.Equal(SlotState.Fitted, shop.Machine.SlotState());
    }

    [Fact]
    public void Lifting_with_the_cover_on_or_the_power_on_is_refused_with_the_reason_and_the_card_stays()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        shop.Machine.CloseChassis();
        Assert.Equal(Refusal.CoverMustBeOff, Lift(shop, carry, CarryOrigin.Slot));
        shop.Machine.OpenChassis();
        shop.Machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, Lift(shop, carry, CarryOrigin.Slot));
        Assert.Equal(SlotState.Seated, shop.Machine.SlotState());
        Assert.Null(carry.Carried);
    }

    [Fact]
    public void A_lifted_dead_card_dropped_on_the_bin_is_gone_and_the_slot_is_empty()
    {
        var (shop, carry) = Open();
        var dead = shop.Machine.SlotCard();
        UnscrewDead(shop);
        Assert.Null(Lift(shop, carry, CarryOrigin.Slot));
        Assert.Same(dead, carry.Carried);
        Assert.Equal(SlotState.Empty, shop.Machine.SlotState());
        var result = carry.Drop(CarryTarget.Bin, SlotPlace);
        Assert.Equal(new CarryResult(CarryPlace.Bin, null), result);
        Assert.Null(carry.Carried);
        Assert.Null(shop.RestPlace.Card);
    }

    [Fact]
    public void A_bought_card_is_lifted_off_the_rest_spot_and_fitted_in_the_empty_slot_but_not_yet_screwed()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        Lift(shop, carry, CarryOrigin.Slot);
        carry.Drop(CarryTarget.Bin, SlotPlace);
        Assert.Null(shop.Stock.TryTake());
        Assert.Null(Lift(shop, carry, CarryOrigin.Rest));
        Assert.Null(shop.RestPlace.Card);
        Assert.Equal(new CarryResult(CarryPlace.Slot, null), carry.Drop(CarryTarget.Slot, SlotPlace));
        Assert.Equal(SlotState.Seated, shop.Machine.SlotState());
        shop.Machine.PowerOn();
        shop.Machine.Advance(shop.Machine.Board().StartUpSeconds);
        Assert.True(shop.Machine.BootedSinceChange);
    }

    [Fact]
    public void Fitting_with_the_power_on_is_refused_and_the_card_stays_in_the_hand()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        Lift(shop, carry, CarryOrigin.Slot);
        carry.Drop(CarryTarget.Bin, SlotPlace);
        shop.Stock.TryTake();
        var bought = shop.RestPlace.Card;
        shop.Machine.PowerOn();
        Lift(shop, carry, CarryOrigin.Rest);
        var result = carry.Drop(CarryTarget.Slot, SlotPlace);
        Assert.Equal(new CarryResult(CarryPlace.Hand, Refusal.PowerMustBeOff), result);
        Assert.Equal(SlotState.Empty, shop.Machine.SlotState());
        Assert.Same(bought, carry.Carried);
        Assert.Null(shop.RestPlace.Card);
    }

    [Fact]
    public void Fitting_with_the_cover_on_is_refused_and_the_card_stays_in_the_hand()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        Lift(shop, carry, CarryOrigin.Slot);
        carry.Drop(CarryTarget.Bin, SlotPlace);
        shop.Stock.TryTake();
        var bought = shop.RestPlace.Card;
        shop.Machine.CloseChassis();
        Lift(shop, carry, CarryOrigin.Rest);
        Assert.Equal(Refusal.CoverMustBeOff, carry.Drop(CarryTarget.Slot, SlotPlace).Refusal);
        Assert.Same(bought, carry.Carried);
    }

    [Fact]
    public void A_card_dropped_on_a_taken_slot_stays_in_the_hand()
    {
        var (shop, carry) = Open();
        var dead = shop.Machine.SlotCard();
        shop.Stock.TryTake();
        Lift(shop, carry, CarryOrigin.Rest);
        var result = carry.Drop(CarryTarget.Slot, SlotPlace);
        Assert.Equal(new CarryResult(CarryPlace.Hand, Refusal.SlotTaken), result);
        Assert.Same(dead, shop.Machine.SlotCard());
        Assert.NotNull(carry.Carried);
    }

    [Fact]
    public void A_card_lifted_from_the_slot_and_dropped_elsewhere_goes_to_the_box_and_not_the_rest_place()
    {
        var (shop, carry) = Open();
        var dead = shop.Machine.SlotCard();
        UnscrewDead(shop);
        Lift(shop, carry, CarryOrigin.Slot);
        Assert.Equal(new CarryResult(CarryPlace.Box, null), carry.Drop(CarryTarget.Elsewhere, SlotPlace));
        Assert.Same(dead, shop.Box.At(0));
        Assert.Null(shop.RestPlace.Card);
    }

    [Fact]
    public void A_card_dropped_over_the_box_goes_into_it_whatever_it_came_from()
    {
        var (shop, carry) = Open();
        shop.Stock.TryTake();
        var bought = shop.RestPlace.Card;
        Lift(shop, carry, CarryOrigin.Rest);
        Assert.Equal(new CarryResult(CarryPlace.Box, null), carry.Drop(CarryTarget.Box, SlotPlace));
        Assert.Same(bought, shop.Box.At(0));
        Assert.Null(shop.RestPlace.Card);
    }

    [Fact]
    public void A_card_from_the_rest_place_dropped_elsewhere_goes_back_to_the_rest_place()
    {
        var (shop, carry) = Open();
        shop.Stock.TryTake();
        var bought = shop.RestPlace.Card;
        Lift(shop, carry, CarryOrigin.Rest);
        Assert.Equal(new CarryResult(CarryPlace.Rest, null), carry.Drop(CarryTarget.Elsewhere, SlotPlace));
        Assert.Same(bought, shop.RestPlace.Card);
        Assert.Equal(0, shop.Box.Count);
    }

    [Fact]
    public void A_part_lifted_from_the_box_leaves_it_and_is_found_by_its_id_not_by_equality_or_position()
    {
        var (shop, carry) = Open();
        var first = Card.Working(TestMachines.NewUnit());
        var second = Card.Working(TestMachines.NewUnit());
        var third = Card.Working(TestMachines.NewUnit());
        shop.Box.Put(first);
        shop.Box.Put(second);
        shop.Box.Put(third);
        Assert.Null(carry.TryLiftFromBox(second.Unit));
        Assert.Same(second, carry.Carried);
        Assert.Equal(Refusal.PutOtherCardDown, carry.TryLiftFromBox(third.Unit));
        carry.Drop(CarryTarget.Bin, SlotPlace);
        Assert.Equal(BoxedAround, shop.Box.Count);
        Assert.Same(first, shop.Box.At(0));
        Assert.Same(third, shop.Box.At(1));
        Assert.Throws<ArgumentException>(() => carry.TryLiftFromBox(TestMachines.NewUnit()));
    }

    [Fact]
    public void A_card_lifted_from_the_box_and_dropped_elsewhere_goes_back_into_the_box()
    {
        var (shop, carry) = Open();
        shop.Box.Put(Card.DeadVga);
        Lift(shop, carry, CarryOrigin.Box);
        Assert.Equal(new CarryResult(CarryPlace.Box, null), carry.Drop(CarryTarget.Elsewhere, SlotPlace));
        Assert.Equal(1, shop.Box.Count);
    }

    [Fact]
    public void A_card_lifted_from_the_box_is_fitted_in_the_empty_slot_and_the_box_is_empty()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        Lift(shop, carry, CarryOrigin.Slot);
        carry.Drop(CarryTarget.Box, SlotPlace);
        shop.Box.Put(Card.WorkingVga);
        Lift(shop, carry, CarryOrigin.Box, 1);
        Assert.Equal(new CarryResult(CarryPlace.Slot, null), carry.Drop(CarryTarget.Slot, SlotPlace));
        Assert.Same(Card.WorkingVga, shop.Machine.SlotCard());
        Assert.Equal(1, shop.Box.Count);
    }

    [Fact]
    public void A_card_lifted_from_the_box_stays_in_the_hand_when_its_drop_on_the_slot_is_refused()
    {
        var (shop, carry) = Open();
        shop.Box.Put(Card.WorkingVga);
        Lift(shop, carry, CarryOrigin.Box);
        var result = carry.Drop(CarryTarget.Slot, SlotPlace);
        Assert.Equal(new CarryResult(CarryPlace.Hand, Refusal.SlotTaken), result);
        Assert.Same(Card.WorkingVga, carry.Carried);
        Assert.Equal(0, shop.Box.Count);
        Assert.Equal(new CarryResult(CarryPlace.Box, null), carry.Drop(CarryTarget.Box, SlotPlace));
        Assert.Same(Card.WorkingVga, shop.Box.At(0));
    }

    [Fact]
    public void A_card_lifted_from_the_box_and_dropped_on_the_bin_is_gone()
    {
        var (shop, carry) = Open();
        shop.Box.Put(Card.DeadVga);
        Lift(shop, carry, CarryOrigin.Box);
        Assert.Equal(new CarryResult(CarryPlace.Bin, null), carry.Drop(CarryTarget.Bin, SlotPlace));
        Assert.Equal(0, shop.Box.Count);
    }

    [Fact]
    public void A_part_that_is_not_a_card_is_carried_like_any_other_but_the_slot_refuses_it_and_it_stays_in_the_hand_until_the_box_takes_it()
    {
        var (shop, carry) = Open();
        var disk = new LooseDisk();
        shop.Box.Put(disk);
        Assert.Null(carry.TryLiftFromBox(disk.Unit));
        Assert.Same(disk, carry.Carried);
        Assert.Equal(new CarryResult(CarryPlace.Hand, Refusal.WrongKind), carry.Drop(CarryTarget.Slot, SlotPlace));
        Assert.Same(disk, carry.Carried);
        Assert.Equal(CarryPlace.Box, carry.Drop(CarryTarget.Elsewhere, SlotPlace).Now);
        Assert.Same(disk, shop.Box.At(0));
    }

    private sealed class LooseDisk : IPart
    {
        public UnitId Unit { get; } = TestMachines.NewUnit();

        public string ModelId => "base/hard-disk/hd40";

        public string? Fits => "drive-3.5";
    }

    [Fact]
    public void A_second_lift_while_carrying_is_refused()
    {
        var (shop, carry) = Open();
        shop.Stock.TryTake();
        UnscrewDead(shop);
        Lift(shop, carry, CarryOrigin.Slot);
        Assert.Equal(Refusal.PutOtherCardDown, Lift(shop, carry, CarryOrigin.Rest));
    }

    [Fact]
    public void Lifting_from_an_empty_rest_spot_or_dropping_with_nothing_carried_is_a_programming_error()
    {
        var (shop, carry) = Open();
        Assert.Throws<InvalidOperationException>(() => carry.TryLiftFromRest());
        Assert.Throws<ArgumentOutOfRangeException>(() => Lift(shop, carry, CarryOrigin.Box));
        Assert.Throws<InvalidOperationException>(() => carry.Drop(CarryTarget.Bin, SlotPlace));
        Assert.Throws<ArgumentNullException>(() => new PartCarry(null!));
    }

    // The slot's own guards judge every drop: with the cover back on, the card is refused where it came from and stays in the hand.
    [Fact]
    public void A_card_from_the_slot_whose_put_back_is_refused_stays_in_the_hand_and_can_go_to_the_box()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        var dead = shop.Machine.SlotCard();
        Lift(shop, carry, CarryOrigin.Slot);
        shop.Machine.CloseChassis();
        Assert.Equal(new CarryResult(CarryPlace.Hand, Refusal.CoverMustBeOff), carry.Drop(CarryTarget.Slot, SlotPlace));
        Assert.Null(shop.Machine.SlotCard());
        Assert.Same(dead, carry.Carried);
        carry.Drop(CarryTarget.Box, SlotPlace);
        Assert.Same(dead, shop.Box.At(0));
    }

    // AC6: a card goes back into the slot only through the machine's guarded fit.
    [Fact]
    public void A_card_from_a_slot_taken_in_the_meantime_stays_in_the_hand()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        var dead = shop.Machine.SlotCard();
        Lift(shop, carry, CarryOrigin.Slot);
        Assert.Null(shop.Machine.TryFit(TestMachines.CardConnector, Card.WorkingVga));
        Assert.Equal(new CarryResult(CarryPlace.Hand, Refusal.SlotTaken), carry.Drop(CarryTarget.Slot, SlotPlace));
        Assert.Same(dead, carry.Carried);
        Assert.Equal(0, shop.Box.Count);
    }

    [Fact]
    public void A_refused_drop_announces_a_change_and_a_second_try_on_a_free_slot_fits_the_part()
    {
        var (shop, carry) = Open();
        UnscrewDead(shop);
        Lift(shop, carry, CarryOrigin.Slot);
        shop.Machine.CloseChassis();
        var changes = 0;
        carry.Changed += () => changes++;
        Assert.Equal(CarryPlace.Hand, carry.Drop(CarryTarget.Slot, SlotPlace).Now);
        shop.Machine.OpenChassis();
        Assert.Equal(new CarryResult(CarryPlace.Slot, null), carry.Drop(CarryTarget.Slot, SlotPlace));
        Assert.Null(carry.Carried);
        Assert.Equal(LiftAndDrop, changes);
    }

    [Fact]
    public void The_carry_announces_each_lift_and_drop()
    {
        var (shop, carry) = Open();
        var changes = 0;
        carry.Changed += () => changes++;
        UnscrewDead(shop);
        Lift(shop, carry, CarryOrigin.Slot);
        carry.Drop(CarryTarget.Bin, SlotPlace);
        Assert.Equal(LiftAndDrop, changes);
    }
}
