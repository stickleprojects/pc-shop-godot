using System;
using Godot;
using PcShop.Core.Bios;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Game.Chassis;
using PcShop.Presentation;

namespace PcShop.Game.Peripherals;

/// <summary>
/// What the monitor shows (R5, R9): a <see cref="SubViewport"/> with a label in the game's font, drawn on the model's <c>screen</c> mesh, and its light.
/// It follows the machine: the label holds <see cref="PostScreen.TextAt"/> for the time since the machine booted, and nothing while the machine gives no picture, whatever took its power away.
/// </summary>
public partial class MonitorView : Node
{
    /// <summary>The name of the screen mesh in the monitor model.</summary>
    public const string ScreenName = "screen";

    /// <summary>The name of the monitor light's mesh in the monitor model.</summary>
    public const string LightName = "monitor_light";

    private const string FontPath = "res://assets/fonts/label.fnt";

    private static readonly Color Background = Colors.Black;
    private static readonly Color Ink = new(0.75f, 1f, 0.75f);

    private PostScreen? _post;
    private Label? _text;
    private double _seconds;
    private bool _booted;
    private Machine? _machine;

    /// <summary>What the screen shows now.</summary>
    public string Text => _text?.Text ?? string.Empty;

    /// <summary>The monitor light's mesh.</summary>
    public MeshInstance3D Lamp { get; private set; } = null!;

    /// <summary>The mesh the picture is on.</summary>
    public MeshInstance3D? Screen { get; private set; }

    /// <summary>The viewport that draws the picture.</summary>
    public SubViewport? View { get; private set; }

    /// <summary>Puts the viewport's picture on the screen mesh of <paramref name="monitor"/>, sized to the script's widest line and its rows.</summary>
    public void Setup(Node3D monitor, PostScript script, Machine machine)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        _machine = machine ?? throw new ArgumentNullException(nameof(machine));
        _post = new PostScreen(script, () => machine.Chassis.Motherboard?.HasDriveController ?? false, machine.Chassis.IsFitted);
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
        Lamp = PowerLights.Lamp(monitor, LightName);
        machine.Changed += Follow;
        machine.Checked += ShowChecks;
        Follow();
    }

    public override void _ExitTree()
    {
        if (_machine is not null)
        {
            _machine.Changed -= Follow;
            _machine.Checked -= ShowChecks;
        }
    }

    // Every change of the machine: the light, and a blank screen when there is no picture (the power went, however it went).
    private void Follow()
    {
        PowerLights.Paint(Lamp, PowerSigns.Of(_machine!).MonitorLight == MonitorLight.Green ? PowerLights.Green : PowerLights.Amber);
        if (!_machine!.HasPicture)
        {
            _booted = false;
            Refresh();
        }
    }

    // The checks have run: a machine that boots starts the POST screen from its first moment.
    private void ShowChecks(PostResult result)
    {
        _booted = result.Boots;
        _seconds = 0;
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
