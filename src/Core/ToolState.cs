using System;

namespace PcShop.Core;

/// <summary>The tools the tool bar offers.</summary>
public enum Tool
{
    /// <summary>No tool chosen: the hands are empty.</summary>
    None,

    /// <summary>The screwdriver.</summary>
    Screwdriver,
}

/// <summary>Which tool is chosen. Choosing the chosen tool again puts it back.</summary>
public sealed class ToolState
{
    /// <summary>The tool in hand.</summary>
    public Tool Selected { get; private set; }

    /// <summary>Raised after <see cref="Selected"/> changes.</summary>
    public event Action<Tool>? Changed;

    /// <summary>Chooses <paramref name="tool"/>; the one already chosen goes back (None).</summary>
    public void Toggle(Tool tool) => Select(Selected == tool ? Tool.None : tool);

    /// <summary>Chooses <paramref name="tool"/> (None puts the tool back).</summary>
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
