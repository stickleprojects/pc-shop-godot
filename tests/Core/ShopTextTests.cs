using System;
using Xunit;

namespace PcShop.Core.Tests;

public class ShopTextTests
{
    private const string Name = "386 AT";
    private const int Year = 1989;
    private const int Pay = 120;
    private const int Price = 45;
    private const double StartUpSeconds = 1;
    private const string CaseId = "at-desktop";
    private const string FanId = "psu-fan";

    [Fact]
    public void The_machine_line_is_the_name_and_the_year()
    {
        Assert.Equal($"{Name} ({Year})", ShopText.MachineLine(new MachineInfo(Name, Year, StartUpSeconds, CaseId, FanId)));
    }

    [Fact]
    public void The_pay_and_the_price_are_written_as_pounds()
    {
        Assert.Equal($"Pays £{Pay}", ShopText.PayLine(Pay));
        Assert.Equal($"VGA card £{Price}", ShopText.StockLine("VGA card", Price));
        Assert.Equal($"£{Price}", Wallet.Pounds(Price));
    }

    [Theory]
    [InlineData(JobState.Offered, "Offered")]
    [InlineData(JobState.Accepted, "Accepted")]
    [InlineData(JobState.Closed, "Closed")]
    public void Every_job_state_has_its_word(JobState state, string word)
    {
        Assert.Equal(word, ShopText.StateLine(state));
    }

    [Fact]
    public void A_criterion_line_has_a_tick_box_and_the_words()
    {
        var criterion = new SuccessCriterion(CriterionCheck.CoverOn, "Cover back on");
        Assert.Equal("[ ] Cover back on", ShopText.CriterionLine(criterion, false));
        Assert.Equal("[x] Cover back on", ShopText.CriterionLine(criterion, true));
    }

    [Fact]
    public void The_not_done_line_says_the_words_the_ticket_has()
    {
        Assert.Equal("not done yet: Cover back on", ShopText.NotDoneLine(new SuccessCriterion(CriterionCheck.CoverOn, "Cover back on")));
    }

    [Fact]
    public void Every_shipped_criterion_fits_beside_the_monitor_s_glass()
    {
        const int WidestWords = 18; // the font is 8 px wide: the ticket's lines, with their tick box, end before the monitor's glass at the start view
        Assert.All(ShopTests.Shipped().Criteria, criterion => Assert.True(criterion.Words.Length <= WidestWords, criterion.Words));
    }

    [Fact]
    public void Bad_arguments_are_programming_errors()
    {
        Assert.Throws<ArgumentNullException>(() => ShopText.MachineLine(null!));
        Assert.Throws<ArgumentNullException>(() => ShopText.StockLine(null!, Price));
        Assert.Throws<ArgumentNullException>(() => ShopText.CriterionLine(null!, true));
        Assert.Throws<ArgumentNullException>(() => ShopText.NotDoneLine(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShopText.StateLine((JobState)(-1)));
    }
}
