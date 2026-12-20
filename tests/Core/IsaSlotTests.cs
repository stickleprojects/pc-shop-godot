using System;
using PcShop.Core.Parts;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class IsaSlotTests
{
    private const int SeatAndRemove = 2;

    private static IsaSlot Seated(Card card)
    {
        var slot = new IsaSlot();
        slot.TrySeat(card);
        return slot;
    }

    [Fact]
    public void A_new_slot_is_empty()
    {
        Assert.Null(new IsaSlot().Card);
    }

    [Fact]
    public void A_slot_made_with_a_fitted_card_holds_it()
    {
        Assert.Same(Card.DeadVga, IsaSlot.WithFitted(Card.DeadVga).Card);
    }

    [Fact]
    public void Seating_into_a_taken_slot_is_refused()
    {
        var slot = Seated(Card.DeadVga);
        Assert.Equal(Refusal.SlotTaken, slot.TrySeat(Card.WorkingVga));
        Assert.Same(Card.DeadVga, slot.Card);
    }

    [Fact]
    public void Seating_and_removing_a_card_each_announce_a_change_and_a_refusal_does_not()
    {
        var slot = new IsaSlot();
        var changes = 0;
        slot.Changed += () => changes++;
        slot.TrySeat(Card.WorkingVga);
        slot.TrySeat(Card.DeadVga);
        slot.TryRemove(out _);
        slot.TryRemove(out _);
        Assert.Equal(SeatAndRemove, changes);
    }

    [Fact]
    public void Removing_hands_the_card_out_and_empties_the_slot()
    {
        var slot = IsaSlot.WithFitted(Card.DeadVga);
        Assert.Null(slot.TryRemove(out var card));
        Assert.Same(Card.DeadVga, card);
        Assert.Null(slot.Card);
    }

    [Fact]
    public void Removing_from_an_empty_slot_is_refused()
    {
        Assert.Equal(Refusal.SlotEmpty, new IsaSlot().TryRemove(out var card));
        Assert.Null(card);
    }

    [Fact]
    public void Null_cards_are_programming_errors()
    {
        Assert.Throws<ArgumentNullException>(() => IsaSlot.WithFitted(null!));
        Assert.Throws<ArgumentNullException>(() => new IsaSlot().TrySeat(null!));
    }
}
