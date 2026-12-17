using System;
using System.Collections.Generic;
using Xunit;

namespace PcShop.Core.Tests;

public class SlotFitTests
{
    private static readonly IReadOnlyDictionary<string, double> NoFacts = new Dictionary<string, double>();

    private static Part PartFitting(string fits) => new("test/hard-disk/d1", "Disk", fits, NoFacts);

    [Fact]
    public void A_slot_takes_a_part_whose_fit_is_what_the_slot_takes()
    {
        Assert.Null(SlotFit.Refusal("drive-5.25", PartFitting("drive-5.25")));
    }

    [Theory]
    [InlineData("drive-3.5")]
    [InlineData("motherboard")]
    [InlineData("Drive-5.25")]
    public void A_slot_refuses_any_other_part_and_gives_the_reason(string takes)
    {
        var reason = SlotFit.Refusal(takes, PartFitting("drive-5.25"));
        Assert.Equal($"the slot takes '{takes}' and test/hard-disk/d1 fits 'drive-5.25'", reason);
    }

    [Fact]
    public void Null_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => SlotFit.Refusal(null!, PartFitting("x")));
        Assert.Throws<ArgumentNullException>(() => SlotFit.Refusal("x", null!));
    }
}
