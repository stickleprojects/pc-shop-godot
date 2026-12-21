using System;
using PcShop.Presentation;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class MessageStateTests
{
    // How far short of the full time a tick stops: the message must still be there.
    private const double JustShort = 0.1;

    // The line changes twice in a message's life: when it appears and when it goes.
    private const int ShownThenCleared = 2;

    [Fact]
    public void A_new_line_shows_nothing()
    {
        var line = new MessageState();
        Assert.False(line.IsShown);
        Assert.Equal(string.Empty, line.Text);
    }

    [Fact]
    public void Clear_takes_a_shown_message_away_at_once_and_does_nothing_when_none_is_shown()
    {
        var line = new MessageState();
        var changes = 0;
        line.Changed += () => changes++;
        line.Clear();
        Assert.Equal(0, changes);
        line.Show(Refusal.NotEnoughMoney);
        line.Clear();
        Assert.False(line.IsShown);
        Assert.Equal(string.Empty, line.Text);
        Assert.Equal(ShownThenCleared, changes);
    }

    [Fact]
    public void A_refusal_shows_its_reason_until_the_time_is_up()
    {
        var line = new MessageState();
        var changes = 0;
        line.Changed += () => changes++;
        line.Show(Refusal.NotEnoughMoney);
        Assert.Equal(Refusal.NotEnoughMoney.Reason(), line.Text);
        Assert.True(line.IsShown);
        line.Tick(MessageState.ShowSeconds - JustShort);
        Assert.True(line.IsShown);
        line.Tick(MessageState.ShowSeconds);
        Assert.False(line.IsShown);
        Assert.Equal(string.Empty, line.Text);
        Assert.Equal(ShownThenCleared, changes);
    }

    [Fact]
    public void A_new_message_replaces_the_old_one_and_restarts_the_time()
    {
        var line = new MessageState();
        line.Show(Refusal.NotEnoughMoney);
        line.Tick(MessageState.ShowSeconds - JustShort);
        line.Show(Refusal.PowerMustBeOff);
        line.Tick(MessageState.ShowSeconds - JustShort);
        Assert.Equal(Refusal.PowerMustBeOff.Reason(), line.Text);
    }

    [Fact]
    public void Time_passing_with_nothing_shown_changes_nothing()
    {
        var line = new MessageState();
        var changes = 0;
        line.Changed += () => changes++;
        line.Tick(MessageState.ShowSeconds);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Bad_arguments_are_programming_errors()
    {
        var line = new MessageState();
        Assert.Throws<ArgumentException>(() => line.Show(string.Empty));
        Assert.Throws<ArgumentOutOfRangeException>(() => line.Tick(-1));
    }
}
