using System;
using Godot;
using PcShop.Core;
using PcShop.Core.Audio;

namespace PcShop.Game;

/// <summary>
/// The Esc menu: Resume and Quit. While it is open the game is paused; the menu itself keeps
/// running (its process mode is Always) so it can close again.
/// </summary>
public partial class PauseMenu : CanvasLayer
{
    private Button? _resume;
    private Button? _quit;

    /// <summary>What Quit does; tests swap it so the test run itself is not ended.</summary>
    public Action<SceneTree> QuitGame { get; set; } = tree => tree.Quit();

    /// <summary>The check button that switches captions on and off (R16).</summary>
    public CheckButton CaptionsToggle => GetNode<CheckButton>("%CaptionsToggle");

    /// <summary>True while the menu is shown and the game is paused.</summary>
    public bool IsOpen => Visible;

    /// <summary>Ties the captions toggle to the captions option: the button shows the option, and switching it changes the option.</summary>
    public void Setup(Captions captions)
    {
        CaptionsToggle.SetPressedNoSignal(captions.Enabled);
        CaptionsToggle.Toggled += captions.Set;
        captions.Changed += CaptionsToggle.SetPressedNoSignal;
    }

    public override void _Ready()
    {
        _resume = GetNode<Button>("%Resume");
        _quit = GetNode<Button>("%Quit");
        _resume.Pressed += Close;
        _quit.Pressed += () => QuitGame(GetTree());
        Visible = false;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }

            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Shows the menu and pauses the game.</summary>
    public void Open()
    {
        Visible = true;
        GetTree().Paused = true;
        _resume!.GrabFocus();
    }

    /// <summary>Hides the menu and carries on.</summary>
    public void Close()
    {
        Visible = false;
        GetTree().Paused = false;
    }
}
