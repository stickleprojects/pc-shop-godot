using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class SlotFitTests
{
    private static readonly IReadOnlyDictionary<string, double> NoFacts = new Dictionary<string, double>();

    private static Part PartFitting(string fits) => new("test/hard-disk/d1", "Disk", fits, NoFacts, []);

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
    public void A_part_that_fits_no_slot_is_refused_by_every_slot_with_the_reason()
    {
        var shipped = TestParts.Catalogue.Find("base/case/at-desktop").Value;
        Assert.Equal("the slot takes 'motherboard' and base/case/at-desktop fits no slot", SlotFit.Refusal("motherboard", shipped));
    }

    [Theory]
    [InlineData("base/power-supply/abc1", "power-supply")]
    [InlineData("base/fan/f80", "fan")]
    [InlineData("base/hard-disk/hd40", "drive-3.5")]
    [InlineData("base/drive-cage/cage525", "drive-5.25")]
    [InlineData("base/motherboard/mb386", "motherboard")]
    [InlineData("base/graphics-card/vga16", "isa")]
    public void Each_shipped_part_is_accepted_by_its_own_slot_kind_only(string id, string takes)
    {
        var part = TestParts.Catalogue.Find(id).Value;
        Assert.Null(SlotFit.Refusal(takes, part));
        foreach (var other in new[] { "power-supply", "fan", "drive-5.25", "drive-3.5", "motherboard", "isa" }.Where(kind => kind != takes))
        {
            Assert.Contains($"the slot takes '{other}' and {id} fits '{takes}'", SlotFit.Refusal(other, part), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Null_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => SlotFit.Refusal(null!, PartFitting("x")));
        Assert.Throws<ArgumentNullException>(() => SlotFit.Refusal("x", null!));
    }
}
