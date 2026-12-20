using Godot;
using PcShop.Presentation;

namespace PcShop.Game.Display;

/// <summary>
/// The game's window: it holds it to a smallest size of the 640x480 frame itself, and opens it once, where and how big
/// <see cref="WindowFit.Opening"/> decides. How the frame fills the window is the project's stretch settings (viewport
/// mode, fractional scale, aspect kept).
/// </summary>
public partial class GameWindow : Node
{
    private const string HeadlessDisplay = "headless";

    /// <summary>The smallest window the game allows, from the frame size in the project settings.</summary>
    public static Vector2I MinimumWindowSize() => WindowFit.MinimumSize(FrameSize());

    // The window opens once per run: a scene loaded again later (the tests load it often) leaves the window as it is.
    private static bool _opened;

    /// <summary>For the tests: the next scene loaded opens the window, as the first one of a run does.</summary>
    public static void OpenOnNextLoad() => _opened = false;

    public override void _Ready()
    {
        var window = GetWindow();
        window.MinSize = MinimumWindowSize();
        if (_opened || DisplayServer.GetName() == HeadlessDisplay)
        {
            return;
        }

        _opened = true;
        var usable = DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
        var opened = WindowFit.Opening(usable, Decorations(window.GetWindowId()), FrameSize());
        window.Size = opened.Size;
        window.Position = opened.Position;
    }

    /// <summary>What the window manager has put around the window now: nothing yet, before it has shown the window.</summary>
    private static WindowDecorations Decorations(int windowId)
    {
        var client = DisplayServer.WindowGetSize(windowId);
        var outer = DisplayServer.WindowGetSizeWithDecorations(windowId);
        var topLeft = DisplayServer.WindowGetPosition(windowId) - DisplayServer.WindowGetPositionWithDecorations(windowId);
        return new WindowDecorations(topLeft, outer - client);
    }

    private static Vector2I FrameSize()
    {
        var width = (int)ProjectSettings.GetSetting("display/window/size/viewport_width");
        var height = (int)ProjectSettings.GetSetting("display/window/size/viewport_height");
        return new Vector2I(width, height);
    }
}
