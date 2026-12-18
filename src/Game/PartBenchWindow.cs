using System;
using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The test bench's window (change 0028, <c>make bench PART=id</c>): the part alone on the bench's own scene (<c>scenes/part_bench.tscn</c>), turned by a left drag, and the start-up
/// checks stepped with Right and Left (or Space), one answer at a time, as the report gives them. It shows nothing else: no tool bar, no button, no way to change the part. The turn and
/// the stepping are <see cref="PartTurn"/> and <see cref="StageStepper"/>; this node only shows them.
/// </summary>
public partial class PartBenchWindow : Node
{
    /// <summary>The command-line argument (after <c>--</c>) that names the part: <c>-- --part base/hard-disk/hd40</c>.</summary>
    public const string PartArgument = "--part";

    private const string RulesPath = "res://data/machine_rules.json";
    private const string PretendJobPath = "res://data/first_job.json";
    private const string ModelFile = "model.glb";

    // Chosen, not derived: how much of the picture the part's bounding sphere fills, the bench's own value (PartBenchPicturesTest); the eye's height above the part's middle, as a fraction of its distance.
    private const float Margin = 1.15f;
    private const float EyeHeight = 0.15f;

    // Chosen, not derived: the floor's size, a multiple of the part's widest side, and its thickness in metres.
    private const float FloorSpread = 4f;
    private const float FloorThickness = 0.01f;
    private const float Half = 0.5f;

    private readonly PartTurn _turn = new();
    private StageStepper? _stepper;
    private Node3D? _pivot;
    private bool _turning;

    /// <summary>The label that shows the one answer of the stage now.</summary>
    public Label Answer => GetNode<Label>("%Answer");

    /// <summary>The label that names the part.</summary>
    public Label PartName => GetNode<Label>("%PartName");

    /// <summary>The node the part hangs on, which turns.</summary>
    public Node3D Pivot => _pivot ?? throw new InvalidOperationException("no part is open yet");

    /// <summary>The stage shown, counting from 0.</summary>
    public int StageIndex => _stepper?.Index ?? 0;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        var at = Array.IndexOf(args, PartArgument);
        if (at >= 0 && at + 1 < args.Length)
        {
            Open(args[at + 1]);
        }
    }

    /// <summary>Opens the part with <paramref name="id"/>: its model on the bench and the report's answers ready to step through. Throws, naming the id, when there is no such part.</summary>
    /// <param name="id">The part's id.</param>
    public void Open(string id)
    {
        var rules = MachineRules.Parse(Godot.FileAccess.GetFileAsString(RulesPath));
        var catalogue = ShopLoader.Catalogue();
        var conditions = MachineConditions.Standard(rules.Value, ModelBounds);
        var job = ShopData.Parse(Godot.FileAccess.GetFileAsString(PretendJobPath), catalogue);
        var report = PartReport.Of(id, catalogue, conditions, job.Value.Parts, job.Value.Machine.Name);
        if (!report.IsValid)
        {
            throw new InvalidOperationException($"{id}: {report.Error}");
        }

        var scene = GD.Load<PackedScene>($"{ShopLoader.FolderOf(id)}/{ModelFile}") ?? throw new InvalidOperationException($"{id}: there is no model");
        var model = scene.Instantiate<Node3D>();
        _pivot = new Node3D { Name = "Pivot" };
        GetNode<Node3D>("Bench/Stage").AddChild(_pivot);
        _pivot.AddChild(model);
        Frame(model);
        _stepper = new StageStepper(report.Value.Stages);
        PartName.Text = $"{report.Value.Name} ({id})";
        ShowStage();
    }

    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                _turning = button.Pressed;
                break;
            case InputEventMouseMotion motion when _turning && _pivot is not null:
                _turn.Drag(motion.Relative.X, motion.Relative.Y);
                _pivot.Rotation = new Vector3(Mathf.DegToRad((float)_turn.Pitch), Mathf.DegToRad((float)_turn.Yaw), 0);
                break;
            case InputEventKey { Pressed: true, Echo: false } key when _stepper is not null:
                if (key.Keycode is Key.Right or Key.Space)
                {
                    _stepper.Next();
                }
                else if (key.Keycode is Key.Left)
                {
                    _stepper.Previous();
                }
                else
                {
                    return;
                }

                ShowStage();
                break;
        }
    }

    // The window shows the one answer of the stage now.
    private void ShowStage()
    {
        if (_stepper is not null)
        {
            Answer.Text = $"{(_stepper.Index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)} of {_stepper.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)}: {_stepper.Line}";
        }
    }

    private static GlbBounds? ModelBounds(string id)
    {
        var path = $"{ShopLoader.FolderOf(id)}/{ModelFile}";
        var bytes = Godot.FileAccess.GetFileAsBytes(path);
        return bytes.Length == 0 ? null : GlbBounds.Read(bytes, id).Value;
    }

    // Puts the part's middle on the pivot, the floor under it and the eye in front of it, as the pictures of the part alone do.
    private void Frame(Node3D model)
    {
        Aabb? found = null;
        foreach (var node in model.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            var mesh = (MeshInstance3D)node;
            var box = mesh.GlobalTransform * mesh.GetAabb();
            found = found is { } known ? known.Merge(box) : box;
        }

        var bounds = found ?? throw new InvalidOperationException("the part's model has no mesh");
        model.Position -= bounds.GetCenter();
        var widest = Mathf.Max(bounds.Size.X, Mathf.Max(bounds.Size.Y, bounds.Size.Z));
        var floor = GetNode<MeshInstance3D>("Bench/Floor");
        floor.Scale = new Vector3(widest * FloorSpread, FloorThickness, widest * FloorSpread);
        floor.Position = new Vector3(0, -(bounds.Size.Y * Half) - (FloorThickness * Half), 0);
        var camera = GetNode<Camera3D>("Bench/Camera");
        var distance = bounds.Size.Length() * Half * Margin / Mathf.Sin(Mathf.DegToRad(camera.Fov) * Half);
        camera.Position = new Vector3(0, distance * EyeHeight, distance);
        camera.LookAt(Vector3.Zero, Vector3.Up);
    }
}
