using System;

namespace PcShop.Core.Chassis;

/// <summary>The tools the tool bar offers.</summary>
public enum Tool
{
    /// <summary>No tool chosen: the hands are empty.</summary>
    Hand,

    /// <summary>The screwdriver.</summary>
    Screwdriver,

    /// <summary>The cable tool: connects and removes cables, and works on cables only (change 0038).</summary>
    Cable,
}

/// <summary>Which tool is chosen. Choosing the chosen tool again puts it back.</summary>
public sealed class ToolState
{
    /// <summary>The tool in hand.</summary>
    public Tool Selected { get; private set; }

    /// <summary>Raised after <see cref="Selected"/> changes.</summary>
    public event Action<Tool>? Changed;

    /// <summary>Chooses <paramref name="tool"/>; the one already chosen goes back (Hand).</summary>
    public void Toggle(Tool tool) => Select(Selected == tool ? Tool.Hand : tool);

    /// <summary>Puts the tool in hand back: the empty hand is chosen (a right-click does this, as the hand button does).</summary>
    public void PutToolDown() => Select(Tool.Hand);

    /// <summary>Chooses <paramref name="tool"/> (Hand puts the tool back).</summary>
    public void Select(Tool tool)
    {
        if (tool == Selected)
        {
            return;
        }

        Selected = tool;
        Changed?.Invoke(tool);
    }
}
