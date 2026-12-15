using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The game's window: it holds it to a smallest size of the 640x480 frame itself. How the frame fills the window is the
/// project's stretch settings (viewport mode, fractional scale, aspect kept).
/// </summary>
public partial class GameWindow : Node
{
    /// <summary>The smallest window the game allows, from the frame size in the project settings.</summary>
    public static Vector2I MinimumWindowSize()
    {
        var width = (int)ProjectSettings.GetSetting("display/window/size/viewport_width");
        var height = (int)ProjectSettings.GetSetting("display/window/size/viewport_height");
        return WindowFit.MinimumSize(new Vector2I(width, height));
    }

    public override void _Ready()
    {
        GetWindow().MinSize = MinimumWindowSize();
    }
}
