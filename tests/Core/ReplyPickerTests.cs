using System;
using System.Collections.Generic;
using PcShop.Core.Jobs;
using Xunit;

namespace PcShop.Core.Tests;

public class ReplyPickerTests
{
    private const int Seed = 1;
    private const int Presses = 200; // enough for every reply to come up
    private static readonly string[] Replies = ["still broken", "not done yet", "have another look"];

    [Fact]
    public void Every_reply_comes_up_and_none_twice_running()
    {
        var picker = new ReplyPicker(Replies, new Random(Seed));
        var said = new HashSet<string>();
        var before = string.Empty;
        for (var press = 0; press < Presses; press++)
        {
            var reply = picker.Next();
            Assert.NotEqual(before, reply);
            said.Add(reply);
            before = reply;
        }

        Assert.Equal(new HashSet<string>(Replies), said);
    }

    [Fact]
    public void A_single_reply_is_said_every_time()
    {
        var picker = new ReplyPicker([Replies[0]], new Random(Seed));
        Assert.Equal(Replies[0], picker.Next());
        Assert.Equal(Replies[0], picker.Next());
    }

    [Fact]
    public void Bad_arguments_are_programming_errors()
    {
        Assert.Throws<ArgumentNullException>(() => new ReplyPicker(null!, new Random(Seed)));
        Assert.Throws<ArgumentNullException>(() => new ReplyPicker(Replies, null!));
        Assert.Throws<ArgumentException>(() => new ReplyPicker([], new Random(Seed)));
    }
}
