using System;
using PcShop.Controller;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class PickUpTests
{
    [Theory]
    [InlineData(PartPlace.Bench)]
    [InlineData(PartPlace.Box)]
    public void A_loose_viewable_part_is_held(PartPlace place)
    {
        Assert.Equal(PickUpOutcome.Holds, PickUp.Check(viewable: true, place));
        Assert.Null(PickUp.RefusalFor(PickUpOutcome.Holds));
    }

    [Fact]
    public void A_fitted_viewable_part_has_to_come_out_first()
    {
        var outcome = PickUp.Check(viewable: true, PartPlace.Fitted);
        Assert.Equal(PickUpOutcome.StillFitted, outcome);
        Assert.Equal(Refusal.MustComeOutFirst, PickUp.RefusalFor(outcome));
        Assert.Equal("it has to come out first", PickUp.RefusalFor(outcome)!.Value.Reason());
    }

    [Theory]
    [InlineData(PartPlace.Fitted)]
    [InlineData(PartPlace.Bench)]
    [InlineData(PartPlace.Box)]
    public void A_part_not_marked_viewable_is_ignored_wherever_it_is(PartPlace place)
    {
        var outcome = PickUp.Check(viewable: false, place);
        Assert.Equal(PickUpOutcome.NotViewable, outcome);
        Assert.Null(PickUp.RefusalFor(outcome));
    }

    [Fact]
    public void Every_place_gives_one_answer()
    {
        foreach (var place in Enum.GetValues<PartPlace>())
        {
            Assert.True(Enum.IsDefined(PickUp.Check(viewable: true, place)));
        }
    }
}
