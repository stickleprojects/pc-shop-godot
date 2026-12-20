using System;
using System.Collections.Generic;
using PcShop.Core.Parts;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class IsaSlotTests
{
    private static IsaSlot Seated(Card card)
    {
        var slot = new IsaSlot();
        slot.TrySeat(card);
        return slot;
    }

    [Fact]
    public void A_new_slot_is_empty()
    {
        var slot = new IsaSlot();
        Assert.Equal(SlotState.Empty, slot.State);
        Assert.Null(slot.Card);
        Assert.False(slot.ScrewIn);
    }

    [Fact]
    public void A_seated_card_is_not_fitted_until_screwed_and_the_screw_follows_the_state()
    {
        var slot = Seated(Card.WorkingVga);
        Assert.Equal(SlotState.Seated, slot.State);
        Assert.False(slot.ScrewIn);
        Assert.Null(slot.TryScrew());
        Assert.Equal(SlotState.Fitted, slot.State);
        Assert.True(slot.ScrewIn);
        Assert.Null(slot.TryUnscrew());
        Assert.Equal(SlotState.Seated, slot.State);
    }

    [Fact]
    public void A_slot_made_with_a_fitted_card_has_its_screw_in()
    {
        var slot = IsaSlot.WithFitted(Card.DeadVga);
        Assert.Equal(SlotState.Fitted, slot.State);
        Assert.Same(Card.DeadVga, slot.Card);
    }

    [Fact]
    public void Seating_into_a_taken_slot_is_refused()
    {
        var slot = Seated(Card.DeadVga);
        Assert.Equal(Refusal.SlotTaken, slot.TrySeat(Card.WorkingVga));
        Assert.Same(Card.DeadVga, slot.Card);
    }

    [Fact]
    public void Screwing_and_unscrewing_an_empty_slot_are_refused()
    {
        var slot = new IsaSlot();
        Assert.Equal(Refusal.SlotEmpty, slot.TryScrew());
        Assert.Equal(Refusal.SlotEmpty, slot.TryUnscrew());
    }

    [Fact]
    public void A_screw_already_in_or_out_is_left_alone_without_an_announcement()
    {
        var slot = Seated(Card.WorkingVga);
        var changes = 0;
        slot.Changed += () => changes++;
        Assert.Null(slot.TryUnscrew());
        slot.TryScrew();
        Assert.Null(slot.TryScrew());
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Seating_and_removing_a_card_announce_a_card_change_but_the_screw_does_not()
    {
        var slot = new IsaSlot();
        var order = new List<string>();
        slot.CardChanged += () => order.Add("card");
        slot.Changed += () => order.Add("changed");
        slot.TrySeat(Card.WorkingVga);
        slot.TryScrew();
        slot.TryUnscrew();
        slot.TryRemove(out _);
        Assert.Equal(["card", "changed", "changed", "changed", "card", "changed"], order);
    }

    [Fact]
    public void Removing_needs_the_screw_out_and_empties_the_slot()
    {
        var slot = IsaSlot.WithFitted(Card.DeadVga);
        Assert.Equal(Refusal.BracketScrewIn, slot.TryRemove(out var refused));
        Assert.Null(refused);
        Assert.Equal(SlotState.Fitted, slot.State);
        slot.TryUnscrew();
        Assert.Null(slot.TryRemove(out var card));
        Assert.Same(Card.DeadVga, card);
        Assert.Equal(SlotState.Empty, slot.State);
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
