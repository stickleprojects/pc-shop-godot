using System;
using System.Linq;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

// Change 0032, step 1: the chassis owns the cover and its screws (R1, R2, R3).
public class ChassisTests
{
    private const double Travel = 0.4;
    private const double Hold = ScrewState.DefaultHoldSeconds;
    private const int CoverScrews = 3;
    private const string Connector = "slot.isa.1";

    private static PowerSupply Supply() => new(TestMachines.ShippedFanId);

    private static Chassis.Chassis WithBracket()
    {
        var chassis = TestMachines.BareChassis(Travel, CoverScrews, Hold, Supply());
        chassis.AddBracketScrew(Connector);
        return chassis;
    }

    private static void TakeOut(ScrewState screw) => screw.Hold(Hold);

    private static void PutIn(ScrewState screw) => screw.Refit(Hold);

    [Fact]
    public void The_cover_is_locked_with_one_screw_in_and_stays_locked_with_several()
    {
        var chassis = WithBracket();
        Assert.True(chassis.CoverLocked);
        foreach (var screw in chassis.CoverScrews.Skip(1))
        {
            TakeOut(screw);
            Assert.True(chassis.CoverLocked);
        }

        Assert.Equal(1, chassis.CoverScrewsIn);
        Assert.Equal(CoverDragOutcome.Locked, chassis.DragCover(Travel));
        Assert.True(chassis.CoverClosed);
    }

    [Fact]
    public void The_cover_unlocks_only_when_the_last_screw_is_out_and_locks_again_with_one_back()
    {
        var chassis = WithBracket();
        foreach (var screw in chassis.CoverScrews)
        {
            TakeOut(screw);
        }

        Assert.False(chassis.CoverLocked);
        PutIn(chassis.CoverScrews[0]);
        Assert.True(chassis.CoverLocked);
    }

    [Fact]
    public void A_chassis_with_no_cover_screws_in_is_unlocked_and_the_cover_slides()
    {
        var chassis = TestMachines.BareChassis(Travel, 0, Hold, Supply());
        Assert.False(chassis.CoverLocked);
        Assert.Equal(CoverDragOutcome.SetAside, chassis.DragCover(Travel));
        Assert.False(chassis.CoverClosed);
    }

    [Fact]
    public void The_screws_are_the_cover_screws_and_the_bracket_screw()
    {
        var chassis = WithBracket();
        Assert.Equal(CoverScrews, chassis.CoverScrewCount);
        Assert.Equal(chassis.CoverScrews.Append(chassis.BracketScrew(Connector)), chassis.Screws);
    }

    [Fact]
    public void The_bracket_screw_does_not_lock_the_cover()
    {
        var chassis = WithBracket();
        foreach (var screw in chassis.CoverScrews)
        {
            TakeOut(screw);
        }

        Assert.False(chassis.BracketScrew(Connector).IsOut);
        Assert.False(chassis.CoverLocked);
    }

    [Fact]
    public void All_screws_are_in_only_with_the_bracket_screw_too()
    {
        var chassis = WithBracket();
        Assert.True(chassis.AllScrewsIn);
        TakeOut(chassis.BracketScrew(Connector));
        Assert.False(chassis.AllScrewsIn);
        PutIn(chassis.BracketScrew(Connector));
        TakeOut(chassis.CoverScrews[0]);
        Assert.False(chassis.AllScrewsIn);
    }

    [Fact]
    public void The_inside_is_reached_only_with_the_cover_off()
    {
        var chassis = TestMachines.BareChassis(Travel, 0, Hold, Supply());
        Assert.Equal(Refusal.CoverMustBeOff, chassis.Reach());
        chassis.DragCover(Travel);
        Assert.Null(chassis.Reach());
    }

    [Fact]
    public void A_bracket_screw_that_is_out_is_reported_as_not_screwed_in()
    {
        var chassis = WithBracket();
        Assert.Null(chassis.Secure(Connector));
        TakeOut(chassis.BracketScrew(Connector));
        Assert.Equal(Refusal.NotScrewedIn, chassis.Secure(Connector));
        Assert.Equal("that's not screwed in", Refusal.NotScrewedIn.Reason());
        PutIn(chassis.BracketScrew(Connector));
        Assert.Null(chassis.Secure(Connector));
    }

    [Theory]
    [InlineData(Tool.Hand)]
    [InlineData(Tool.Screwdriver)]
    public void A_press_on_the_switch_with_any_tool_flips_it(Tool tool)
    {
        var chassis = WithBracket();
        chassis.PressSwitch(tool);
        Assert.True(chassis.IsSwitchedOn);
        chassis.PressSwitch(tool);
        Assert.False(chassis.IsSwitchedOn);
    }

    [Fact]
    public void Every_tool_there_is_flips_the_switch_both_ways()
    {
        Assert.All(Enum.GetValues<Tool>(), tool =>
        {
            var chassis = WithBracket();
            chassis.PressSwitch(tool);
            Assert.True(chassis.IsSwitchedOn);
            chassis.PressSwitch(tool);
            Assert.False(chassis.IsSwitchedOn);
        });
    }

    [Fact]
    public void A_mistake_by_the_caller_is_loud()
    {
        var chassis = WithBracket();
        Assert.Throws<ArgumentException>(() => chassis.AddBracketScrew(Connector));
        Assert.Throws<ArgumentException>(() => chassis.BracketScrew("slot.isa.3"));
        Assert.Throws<ArgumentException>(() => chassis.Secure("slot.isa.3"));
        Assert.Throws<ArgumentNullException>(() => new Chassis.Chassis(Travel, 0, Hold, null!, TestMachines.BoardWith(Card.WorkingVga), TestMachines.OneDisk));
        Assert.Throws<ArgumentException>(() => new PowerSupply(string.Empty));
        Assert.Throws<ArgumentOutOfRangeException>(() => TestMachines.BareChassis(Travel, -1, Hold, Supply()));
        Assert.Throws<ArgumentOutOfRangeException>(() => TestMachines.BareChassis(0, CoverScrews, Hold, Supply()));
    }
}
