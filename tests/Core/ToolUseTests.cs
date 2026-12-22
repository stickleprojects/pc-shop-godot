using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

public class ToolUseTests
{
    // plan.md's table: the tools that work on each kind of thing (every other pair is "no").
    private static readonly Dictionary<ThingKind, Tool[]> Table = new()
    {
        [ThingKind.Screw] = new[] { Tool.Screwdriver },
        [ThingKind.ScrewHole] = new[] { Tool.Screwdriver },
        [ThingKind.Cover] = new[] { Tool.Hand },
        [ThingKind.Card] = new[] { Tool.Hand },
        [ThingKind.PowerSwitch] = new[] { Tool.Hand, Tool.Screwdriver },
        [ThingKind.MainsCable] = new[] { Tool.Hand },
        [ThingKind.Bin] = new[] { Tool.Hand },
        [ThingKind.PartsBox] = new[] { Tool.Hand },
        [ThingKind.Dressing] = new[] { Tool.Hand },
        [ThingKind.Cable] = new[] { Tool.Cable },
    };

    public static IEnumerable<object[]> EveryPair() =>
        from tool in Enum.GetValues<Tool>() from kind in ThingKind.All select new object[] { tool, kind };

    [Fact]
    public void The_table_covers_every_kind()
    {
        Assert.Equal(ThingKind.All.Count, Table.Count);
        Assert.All(ThingKind.All, kind => Assert.True(Table.ContainsKey(kind)));
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void Acts_follows_the_plans_table_for_every_pair(Tool tool, ThingKind kind)
    {
        Assert.Equal(Table[kind].Contains(tool), ToolUse.Acts(tool, kind));
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void A_ready_thing_hovers_exactly_when_the_tool_acts_on_it(Tool tool, ThingKind kind)
    {
        Assert.Equal(ToolUse.Acts(tool, kind), ToolUse.Hovers(tool, kind, ready: true));
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void A_thing_that_is_not_ready_never_hovers(Tool tool, ThingKind kind)
    {
        Assert.False(ToolUse.Hovers(tool, kind, ready: false));
    }

    [Fact]
    public void Nothing_under_the_pointer_never_hovers()
    {
        Assert.All(Enum.GetValues<Tool>(), tool => Assert.False(ToolUse.Hovers(tool, null, ready: true)));
    }

    [Fact]
    public void The_hand_and_the_screwdriver_work_on_the_power_switch_and_the_cable_tool_does_not()
    {
        Assert.All(new[] { Tool.Hand, Tool.Screwdriver }, tool => Assert.True(ToolUse.Acts(tool, ThingKind.PowerSwitch)));
        Assert.False(ToolUse.Acts(Tool.Cable, ThingKind.PowerSwitch));
    }

    [Fact]
    public void Several_tools_can_work_on_one_part()
    {
        Assert.True(ThingKind.PowerSwitch.AcceptedTools.Count > 1);
    }

    [Fact]
    public void A_kind_is_named_for_messages()
    {
        Assert.Equal("PowerSwitch", ThingKind.PowerSwitch.ToString());
        Assert.Equal(ThingKind.All.Count, ThingKind.All.Select(kind => kind.Name).Distinct().Count());
    }
}
