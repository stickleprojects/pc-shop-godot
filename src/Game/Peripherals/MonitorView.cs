using System;
using Godot;
using PcShop.Core.Bios;
using PcShop.Presentation;

namespace PcShop.Game.Peripherals;

/// <summary>
/// What the monitor shows (R5, R9): a <see cref="SubViewport"/> with a label in the game's font, drawn on the model's <c>screen</c> mesh.
/// The label holds <see cref="PostScreen.TextAt"/> for the time since the machine booted, and nothing while the power is off or POST failed.
/// </summary>
public partial class MonitorView : Node
{
    /// <summary>The name of the screen mesh in the monitor model.</summary>
    public const string ScreenName = "screen";

    private const string FontPath = "res://assets/fonts/label.fnt";

    private static readonly Color Background = Colors.Black;
    private static readonly Color Ink = new(0.75f, 1f, 0.75f);

    private PostScreen? _post;
    private Label? _text;
    private double _seconds;
    private bool _booted;

    /// <summary>What the screen shows now.</summary>
    public string Text => _text?.Text ?? string.Empty;

    /// <summary>True while the machine has booted and the hard disk LED is lit in the POST screen's flicker (<see cref="PostScreen.DiskLedLitAt"/>).</summary>
    public bool DiskLedLit => _booted && _post is not null && _post.DiskLedLitAt(_seconds);

    /// <summary>The mesh the picture is on.</summary>
    public MeshInstance3D? Screen { get; private set; }

    /// <summary>The viewport that draws the picture.</summary>
    public SubViewport? View { get; private set; }

    /// <summary>Puts the viewport's picture on the screen mesh of <paramref name="monitor"/>, sized to the script's widest line and its rows.</summary>
    public void Setup(Node3D monitor, PostScript script)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        _post = new PostScreen(script);
        var font = GD.Load<Font>(FontPath);
        var cell = font.GetStringSize("W");
        Screen = monitor.FindChild(ScreenName, true, false) as MeshInstance3D
            ?? throw new InvalidOperationException($"the monitor model has no mesh '{ScreenName}'");
        // the screen is a flat quad in the model's X and Y: its shape is the picture's shape, so the text is not stretched
        var face = Screen.GetAabb().Size;
        View = new SubViewport
        {
            Name = "ScreenView",
            Size = ScreenLayout.ViewportSize(_post.Columns, _post.Rows, cell, new Vector2(face.X, face.Y)),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            TransparentBg = false,
            Disable3D = true,
        };
        View.AddChild(new ColorRect { Color = Background, AnchorRight = 1, AnchorBottom = 1 });
        _text = new Label { Name = "ScreenText" };
        _text.AddThemeFontOverride("font", font);
        _text.AddThemeConstantOverride("line_spacing", 0);
        _text.AddThemeColorOverride("font_color", Ink);
        View.AddChild(_text);
        AddChild(View);

        Screen.MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoTexture = View.GetTexture(),
        };
    }

    /// <summary>The machine has booted: the POST screen starts from its first moment.</summary>
    public void Boot()
    {
        _booted = true;
        _seconds = 0;
        Refresh();
    }

    /// <summary>The screen goes blank: the power is off, or POST failed.</summary>
    public void Blank()
    {
        _booted = false;
        Refresh();
    }

    public override void _Process(double delta)
    {
        if (_booted)
        {
            _seconds += delta;
            Refresh();
        }
    }

    private void Refresh()
    {
        if (_text is not null && _post is not null)
        {
            _text.Text = _booted ? _post.TextAt(_seconds) : string.Empty;
        }
    }
}
