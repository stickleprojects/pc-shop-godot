using PcShop.Core.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

public class ToolStateTests
{
    [Fact]
    public void Starts_with_no_tool()
    {
        Assert.Equal(Tool.Hand, new ToolState().Selected);
    }

    [Fact]
    public void Toggle_chooses_then_puts_back()
    {
        var state = new ToolState();
        state.Toggle(Tool.Screwdriver);
        Assert.Equal(Tool.Screwdriver, state.Selected);
        state.Toggle(Tool.Screwdriver);
        Assert.Equal(Tool.Hand, state.Selected);
    }

    [Fact]
    public void Changed_is_raised_only_when_the_tool_changes()
    {
        var state = new ToolState();
        var seen = new System.Collections.Generic.List<Tool>();
        state.Changed += seen.Add;
        state.Select(Tool.Hand);
        state.Select(Tool.Screwdriver);
        state.Select(Tool.Screwdriver);
        state.Select(Tool.Hand);
        Assert.Equal(new[] { Tool.Screwdriver, Tool.Hand }, seen);
    }

    [Fact]
    public void PutToolDown_selects_the_hand()
    {
        var state = new ToolState();
        state.Select(Tool.Screwdriver);
        state.PutToolDown();
        Assert.Equal(Tool.Hand, state.Selected);
        state.PutToolDown();
        Assert.Equal(Tool.Hand, state.Selected);
    }

    [Fact]
    public void Works_without_a_listener()
    {
        var state = new ToolState();
        state.Select(Tool.Screwdriver);
        Assert.Equal(Tool.Screwdriver, state.Selected);
    }
}
