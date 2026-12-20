using System;
using Godot;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Game.Audio;
using PcShop.Game.Peripherals;

namespace PcShop.Game.Chassis;

/// <summary>
/// The lamps that show the machine's power state (R3, R4, R6): the case's power LED, its hard disk LED (it flickers while the POST screen reads the disk) and the monitor's
/// light, and it tells the sound player whether the fan whirrs. <see cref="PowerSigns"/> decides what each shows; this node only paints. Each lamp has an unshaded material of its own, set as the mesh's
/// <see cref="GeometryInstance3D.MaterialOverride"/>, and only its colour changes, so no new shader appears at power-on and the hover tint (the
/// overlay) still draws on top. The colours are exact palette entries, so palette mode keeps them.
/// </summary>
public partial class PowerLights : Node
{
    /// <summary>The name of the power LED's mesh in the case model.</summary>
    public const string PowerLedName = "power_led";

    /// <summary>The name of the hard disk LED's mesh in the case model.</summary>
    public const string DiskLedName = "hard_disk_led";

    /// <summary>The name of the monitor light's mesh in the monitor model.</summary>
    public const string MonitorLightName = "monitor_light";

    /// <summary>Lit green (palette entry #26ed26): the power LED while the power is on, the monitor light while there is a picture.</summary>
    public static readonly Color Green = new("26ed26");

    /// <summary>Amber (palette entry #ed8a26): the monitor light while there is no picture.</summary>
    public static readonly Color Amber = new("ed8a26");

    /// <summary>Dark (palette entry #274927): a lamp that is not lit.</summary>
    public static readonly Color Dark = new("274927");

    private Machine? _machine;
    private SoundPlayer? _sound;
    private MonitorView? _display;

    /// <summary>The power LED's mesh.</summary>
    public MeshInstance3D PowerLed { get; private set; } = null!;

    /// <summary>The hard disk LED's mesh.</summary>
    public MeshInstance3D DiskLed { get; private set; } = null!;

    /// <summary>The monitor light's mesh.</summary>
    public MeshInstance3D MonitorLamp { get; private set; } = null!;

    /// <summary>What colour a lamp is drawn in now: its own material's colour.</summary>
    public static Color ColourOf(MeshInstance3D lamp) =>
        lamp.MaterialOverride is StandardMaterial3D material ? material.AlbedoColor : throw new InvalidOperationException($"{lamp.Name} has no lamp material");

    /// <summary>Takes the lamps from the case and the monitor models and follows <paramref name="machine"/>; <paramref name="sound"/> is told when the fan whirrs, and the disk LED follows <paramref name="display"/>'s clock.</summary>
    public void Setup(Node caseModel, Node monitorModel, Machine machine, SoundPlayer sound, MonitorView display)
    {
        _display = display ?? throw new ArgumentNullException(nameof(display));
        ArgumentNullException.ThrowIfNull(sound);
        _sound = sound;
        ArgumentNullException.ThrowIfNull(caseModel);
        ArgumentNullException.ThrowIfNull(monitorModel);
        _machine = machine ?? throw new ArgumentNullException(nameof(machine));
        PowerLed = Lamp(caseModel, PowerLedName);
        DiskLed = Lamp(caseModel, DiskLedName);
        MonitorLamp = Lamp(monitorModel, MonitorLightName);
        machine.Changed += Show;
        Show();
    }

    public override void _ExitTree()
    {
        if (_machine is not null)
        {
            _machine.Changed -= Show;
        }
    }

    private static MeshInstance3D Lamp(Node model, string name)
    {
        var lamp = model.FindChild(name, true, false) as MeshInstance3D ?? throw new InvalidOperationException($"the model has no mesh '{name}'");
        lamp.MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Dark };
        return lamp;
    }

    private static void Paint(MeshInstance3D lamp, Color colour) => ((StandardMaterial3D)lamp.MaterialOverride).AlbedoColor = colour;

    public override void _Process(double delta) => PaintDisk();

    private void PaintDisk() => Paint(DiskLed, _machine!.IsPoweredOn && _display!.DiskLedLit ? Green : Dark);

    private void Show()
    {
        var signs = PowerSigns.Of(_machine!);
        Paint(PowerLed, signs.CaseLedLit ? Green : Dark);
        PaintDisk();
        Paint(MonitorLamp, signs.MonitorLight == MonitorLight.Green ? Green : Amber);
        _sound!.SetFan(signs.FanWhirrs);
    }
}
