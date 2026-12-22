using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class CardGuardTests
{
    private const bool CoverOff = true;
    private const double Travel = 0.4;
    private const bool CoverOn = false;

    private static Chassis.Chassis ChassisWithCover(bool coverOff)
    {
        var chassis = TestMachines.BareChassis(Travel, 0, ScrewState.DefaultHoldSeconds, new PowerSupply(TestMachines.ShippedFanId) { Unit = TestMachines.NewUnit() });
        if (coverOff)
        {
            chassis.DragCover(Travel);
        }

        return chassis;
    }

    // Change 0038, playtest row B4: the Cable tool acts on cables only, so a press on a card or the cover says nothing.
    [Theory]
    [InlineData(CarryOrigin.Slot, CoverOff)]
    [InlineData(CarryOrigin.Rest, CoverOn)]
    [InlineData(CarryOrigin.Box, CoverOff)]
    public void The_cable_tool_says_nothing_about_a_card(CarryOrigin origin, bool coverOff) =>
        Assert.Null(CardGuard.GuardPress(origin, Tool.Cable, ChassisWithCover(coverOff)));

    [Fact]
    public void Only_a_tool_that_neither_moves_the_cover_nor_works_on_cables_is_told_to_pick_the_hand()
    {
        Assert.Null(CoverGuard.GuardPress(Tool.Hand));
        Assert.Null(CoverGuard.GuardPress(Tool.Cable));
        Assert.Equal(Refusal.HandForCover, CoverGuard.GuardPress(Tool.Screwdriver));
    }

    [Theory]
    [InlineData(CarryOrigin.Rest, CoverOff)]
    [InlineData(CarryOrigin.Rest, CoverOn)]
    [InlineData(CarryOrigin.Box, CoverOff)]
    [InlineData(CarryOrigin.Box, CoverOn)]
    [InlineData(CarryOrigin.Slot, CoverOff)]
    public void A_tool_in_hand_refuses_the_card_it_could_reach(CarryOrigin origin, bool coverOff)
    {
        Assert.Equal(Refusal.ToolInHand, CardGuard.GuardPress(origin, Tool.Screwdriver, ChassisWithCover(coverOff)));
    }

    [Fact]
    public void A_slot_card_under_the_cover_is_left_to_the_screwdrivers_own_message()
    {
        Assert.Null(CardGuard.GuardPress(CarryOrigin.Slot, Tool.Screwdriver, ChassisWithCover(CoverOn)));
    }

    [Theory]
    [InlineData(CarryOrigin.Rest, CoverOff)]
    [InlineData(CarryOrigin.Rest, CoverOn)]
    [InlineData(CarryOrigin.Box, CoverOn)]
    [InlineData(CarryOrigin.Slot, CoverOff)]
    [InlineData(CarryOrigin.Slot, CoverOn)]
    public void Empty_hands_refuse_nothing(CarryOrigin origin, bool coverOff)
    {
        Assert.Null(CardGuard.GuardPress(origin, Tool.Hand, ChassisWithCover(coverOff)));
    }

    [Fact]
    public void The_hand_is_the_only_tool_that_moves_a_card()
    {
        Assert.All(System.Enum.GetValues<Tool>(), tool =>
            Assert.Equal(ToolUse.Acts(tool, ThingKind.Card) || tool == Tool.Cable, CardGuard.GuardPress(CarryOrigin.Rest, tool, ChassisWithCover(CoverOn)) is null));
    }

    [Fact]
    public void The_slot_card_is_reached_only_with_the_cover_off()
    {
        Assert.Null(CardGuard.Reach(onSlotCard: true, ChassisWithCover(CoverOff)));
        Assert.Equal(Refusal.CoverMustBeOff, CardGuard.Reach(onSlotCard: true, ChassisWithCover(CoverOn)));
    }

    [Theory]
    [InlineData(CoverOff)]
    [InlineData(CoverOn)]
    public void Anything_but_the_slot_card_is_not_a_reach_matter(bool coverOff)
    {
        Assert.Null(CardGuard.Reach(onSlotCard: false, ChassisWithCover(coverOff)));
    }
}
