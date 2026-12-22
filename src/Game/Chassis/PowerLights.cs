using System;
using Godot;
using PcShop.Core.Bios;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Game.Audio;

namespace PcShop.Game.Chassis;

/// <summary>
/// The case's lamps that show the machine's power state (R3, R4, R6): its power LED and its hard disk LED (it flickers while the POST screen reads the disk). It also tells the sound player whether the fan whirrs. <see cref="PowerSigns"/> decides what each shows; this node only paints. Each lamp has an unshaded material of its own, set as the mesh's
/// <see cref="GeometryInstance3D.MaterialOverride"/>, and only its colour changes, so no new shader appears at power-on and the hover tint (the
/// overlay) still draws on top. The colours are exact palette entries, so palette mode keeps them.
/// </summary>
public partial class PowerLights : Node
{
    /// <summary>The name of the power LED's mesh in the case model.</summary>
    public const string PowerLedName = "power_led";

    /// <summary>The name of the hard disk LED's mesh in the case model.</summary>
    public const string DiskLedName = "hard_disk_led";

    /// <summary>Lit green (palette entry #26ed26): the power LED while the power is on, the monitor light while there is a picture.</summary>
    public static readonly Color Green = new("26ed26");

    /// <summary>Amber (palette entry #ed8a26): the monitor light while there is no picture.</summary>
    public static readonly Color Amber = new("ed8a26");

    /// <summary>Dark (palette entry #274927): a lamp that is not lit.</summary>
    public static readonly Color Dark = new("274927");

    private Machine? _machine;
    private SoundPlayer? _sound;
    private PostScreen? _post;
    private PostScript? _script;
    private double? _sinceBoot;

    /// <summary>The power LED's mesh.</summary>
    public MeshInstance3D PowerLed { get; private set; } = null!;

    /// <summary>The hard disk LED's mesh.</summary>
    public MeshInstance3D DiskLed { get; private set; } = null!;

    /// <summary>What colour a lamp is drawn in now: its own material's colour.</summary>
    public static Color ColourOf(MeshInstance3D lamp) =>
        lamp.MaterialOverride is StandardMaterial3D material ? material.AlbedoColor : throw new InvalidOperationException($"{lamp.Name} has no lamp material");

    /// <summary>Takes the lamps from the case model and follows <paramref name="machine"/>; <paramref name="sound"/> is told when the fan whirrs, and the disk LED flickers as <paramref name="script"/>'s POST screen reads the disk.</summary>
    public void Setup(Node caseModel, Machine machine, SoundPlayer sound, PostScript script)
    {
        ArgumentNullException.ThrowIfNull(sound);
        ArgumentNullException.ThrowIfNull(caseModel);
        _sound = sound;
        _machine = machine ?? throw new ArgumentNullException(nameof(machine));
        _script = script;
        _post = ScreenOf(machine, script.For(machine.Chassis.HardDisks, machine.Chassis.FloppyDrives));
        PowerLed = Lamp(caseModel, PowerLedName);
        DiskLed = Lamp(caseModel, DiskLedName);
        machine.Changed += Show;
        machine.Checked += StartDisk;
        Show();
    }

    public override void _ExitTree()
    {
        if (_machine is not null)
        {
            _machine.Changed -= Show;
            _machine.Checked -= StartDisk;
        }
    }

    // A dark lamp on the mesh named name in model; the monitor's light is made the same way.
    internal static MeshInstance3D Lamp(Node model, string name)
    {
        var lamp = model.FindChild(name, true, false) as MeshInstance3D ?? throw new InvalidOperationException($"the model has no mesh '{name}'");
        lamp.MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Dark };
        return lamp;
    }

    internal static void Paint(MeshInstance3D lamp, Color colour) => ((StandardMaterial3D)lamp.MaterialOverride).AlbedoColor = colour;

    public override void _Process(double delta)
    {
        _sinceBoot += delta;
        PaintDisk();
    }

    // Each start-up reads the drives the machine finds now (change 0038): the disk LED flickers as that script's reading goes.
    private void StartDisk(PostResult result)
    {
        _post = ScreenOf(_machine!, _script!.For(_machine!.Chassis.HardDisks, _machine.Chassis.FloppyDrives));
        _sinceBoot = result.Boots ? 0 : null;
    }

    private void PaintDisk() => Paint(DiskLed, _sinceBoot is { } seconds && _post!.DiskLedLitAt(seconds) ? Green : Dark);

    private void Show()
    {
        var signs = PowerSigns.Of(_machine!);
        Paint(PowerLed, signs.CaseLedLit ? Green : Dark);
        if (!_machine!.HasPicture)
        {
            _sinceBoot = null;
        }

        PaintDisk();
        _sound!.SetFan(signs.FanWhirrs);
    }

    // The screen of the script for the machine: a card or drive that is not fitted has no line (change 0036).
    private static PostScreen ScreenOf(Machine machine, PostScript script) =>
        new(script, () => machine.Chassis.Motherboard?.HasDriveController ?? false, machine.Chassis.IsFitted);
}
