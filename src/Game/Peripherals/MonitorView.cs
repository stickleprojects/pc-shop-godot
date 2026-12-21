using System;
using System.Linq;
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
    private PostScript? _script;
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
        _script = script;
        _post = ScreenOf(machine, Wide(script));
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

    // The screen is as wide as the script's longest line, whether a drive is found or not, so that a start-up with a drive missing is not cut off.
    private static PostScript Wide(PostScript script)
    {
        var lines = script.Lines.ToList();
        foreach (var drive in script.DriveLines ?? [])
        {
            lines[drive.Index] = lines[drive.Index].Length >= drive.NotFound.Length ? lines[drive.Index] : drive.NotFound;
        }

        return script with { Lines = lines };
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
        // each start-up says which drives the machine finds now: one with its cable out has its own line (change 0038)
        _post = ScreenOf(_machine!, _script!.For(_machine!.Chassis.HardDisks, _machine.Chassis.FloppyDrives));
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

    // The screen of the script for the machine: a card or drive that is not fitted has no line (change 0036).
    private static PostScreen ScreenOf(Machine machine, PostScript script) =>
        new(script, () => machine.Chassis.Motherboard?.HasDriveController ?? false, machine.Chassis.IsFitted);
}
