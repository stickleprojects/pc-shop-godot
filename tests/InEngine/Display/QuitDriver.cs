using Godot;
using PcShop.Tests.Support;

namespace PcShop.Tests.Display;

/// <summary>
/// Run by <see cref="QuitProcessTest"/> in its own headless Godot process, never by a suite. It plays
/// the main scene as a player would: Esc opens the menu, then the Quit button is pressed. It never
/// quits by itself: if the process ends, the game's own default Quit action did it.
/// </summary>
public partial class QuitDriver : Node
{
    private const string MainScene = "res://scenes/main.tscn";
    private const int FramesBeforeEsc = 10;
    private const int FramesBeforeQuit = 10;

    // The process's exit code when the menu did not open, so the test can tell that failure from a clean quit (0).
    private const int MenuNotOpenExitCode = 2;

    private Node? _main;
    private int _frames;

    public override void _Ready()
    {
        _main = GD.Load<PackedScene>(MainScene).Instantiate();
        AddChild(_main);
    }

    public override void _Process(double delta)
    {
        _frames++;
        if (_frames == FramesBeforeEsc)
        {
            var esc = new InputEventKey { Keycode = Key.Escape, Pressed = true };
            Input.ParseInputEvent(esc);
        }
        else if (_frames == FramesBeforeEsc + FramesBeforeQuit)
        {
            var quit = Nodes.Find<Button>(_main!, "Quit");
            // The button must be showing: the menu really opened on Esc.
            if (!quit.IsVisibleInTree())
            {
                GD.PrintErr("QuitDriver: the Quit button is not visible, so Esc did not open the menu");
                GetTree().Quit(MenuNotOpenExitCode);
                return;
            }

            quit.EmitSignal(BaseButton.SignalName.Pressed);
        }
    }
}
