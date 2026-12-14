using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class ToolStateTests
{
    [Fact]
    public void Starts_with_no_tool()
    {
        Assert.Equal(Tool.None, new ToolState().Selected);
    }

    [Fact]
    public void Toggle_chooses_then_puts_back()
    {
        var state = new ToolState();
        state.Toggle(Tool.Screwdriver);
        Assert.Equal(Tool.Screwdriver, state.Selected);
        state.Toggle(Tool.Screwdriver);
        Assert.Equal(Tool.None, state.Selected);
    }

    [Fact]
    public void Changed_is_raised_only_when_the_tool_changes()
    {
        var state = new ToolState();
        var seen = new System.Collections.Generic.List<Tool>();
        state.Changed += seen.Add;
        state.Select(Tool.None);
        state.Select(Tool.Screwdriver);
        state.Select(Tool.Screwdriver);
        state.Select(Tool.None);
        Assert.Equal(new[] { Tool.Screwdriver, Tool.None }, seen);
    }

    [Fact]
    public void Works_without_a_listener()
    {
        var state = new ToolState();
        state.Select(Tool.Screwdriver);
        Assert.Equal(Tool.Screwdriver, state.Selected);
    }
}
