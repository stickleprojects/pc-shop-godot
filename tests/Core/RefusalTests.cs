using System;
using System.Linq;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class RefusalTests
{
    [Fact]
    public void Every_refusal_has_its_own_non_empty_reason()
    {
        var reasons = Enum.GetValues<Refusal>().Select(r => r.Reason()).ToList();
        Assert.All(reasons, reason => Assert.False(string.IsNullOrWhiteSpace(reason)));
        Assert.Equal(reasons.Count, reasons.Distinct().Count());
    }

    [Theory]
    [InlineData(Refusal.NotEnoughMoney, "not enough money")]
    [InlineData(Refusal.PowerMustBeOff, "the power must be off")]
    [InlineData(Refusal.CoverMustBeOff, "the cover must be off")]
    [InlineData(Refusal.ToolInHand, "pick the hand to move the card")]
    [InlineData(Refusal.HandForCover, "pick the hand to move the cover")]
    [InlineData(Refusal.MustComeOutFirst, "it has to come out first")]
    [InlineData(Refusal.NotScrewedIn, "that's not screwed in")]
    public void The_spec_s_messages_are_said(Refusal refusal, string words)
    {
        Assert.Equal(words, refusal.Reason());
    }

    [Fact]
    public void An_undefined_refusal_is_an_error()
    {
        const int Undefined = -1;
        Assert.Throws<ArgumentOutOfRangeException>(() => ((Refusal)Undefined).Reason());
    }
}
