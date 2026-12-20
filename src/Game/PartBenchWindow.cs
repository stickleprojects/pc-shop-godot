using System;
using Godot;
using PcShop.Core;
using PcShop.Tools;

namespace PcShop.Game;

/// <summary>
/// The test bench's window (change 0028, <c>make bench PART=id</c>): the part alone, in the game's own look (<c>scenes/part_bench.tscn</c> shares the game's environment, and has its lights and
/// outline pass) and held as the game's close view holds it: a left drag turns it freely, a right drag, the wheel and + / - zoom, Q and E roll it, Z brings it back (all <see cref="HandHold"/>'s). The start-up
/// checks are stepped with Right and Left (or Space), one answer at a time, as the report gives them. It shows nothing else: no tool bar, no button, no way to change the part. The stepping is
/// <see cref="StageStepper"/>; this node only shows it.
/// </summary>
public partial class PartBenchWindow : Node
{
    /// <summary>The command-line argument (after <c>--</c>) that names the part: <c>-- --part base/hard-disk/hd40</c>.</summary>
    public const string PartArgument = "--part";

    private const string RulesPath = "res://data/machine_rules.json";
    private const string PretendJobPath = "res://data/first_job.json";
    private const string ModelFile = "model.glb";

    // The middle of a range: half a size is from the middle to a side.
    private const float Half = 0.5f;

    // Chosen, not derived: the backdrop's colour, a mid-tone like the blurred desk behind the part in the game (the game's own backdrop is its blurred bench, which the window has not got).
    private static readonly Color Backdrop = new(0.78f, 0.65f, 0.52f);

    private StageStepper? _stepper;
    private HandHold? _hold;
    private Node3D? _pivot;
    private Camera3D? _camera;
    private Vector3 _size;
    private bool _turning;
    private bool _zooming;
    private bool _rollCounterclockwise;
    private bool _rollClockwise;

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
        var fitted = new HandHold(PartPlace.Bench, Transform3D.Identity, _size, _camera!.Fov, HandView.StartTurnOf(model));
        _hold = fitted;
        Apply();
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
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } button:
                _zooming = button.Pressed;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } button when _hold is not null:
                _hold.ZoomStep(button.ButtonIndex == MouseButton.WheelUp);
                Apply();
                break;
            case InputEventMouseMotion motion when _hold is not null:
                if (_turning)
                {
                    _hold.Turn(motion.Relative);
                }

                if (_zooming)
                {
                    _hold.RightDrag(motion.Relative);
                }

                Apply();
                break;
            case InputEventKey key:
                OnKey(key);
                break;
        }
    }

    // Q and E roll the part for as long as they are held down, at HandHold's steady speed.
    public override void _Process(double delta)
    {
        if (_hold is null || _rollCounterclockwise == _rollClockwise)
        {
            return;
        }

        if (_rollCounterclockwise)
        {
            _hold.RollCounterclockwise(delta);
        }
        else
        {
            _hold.RollClockwise(delta);
        }

        Apply();
    }

    // The keys, as the close view has them (+ and - zoom, Z resets, Q and E roll), and Right, Left and Space to step the answers.
    private void OnKey(InputEventKey key)
    {
        var code = key.Keycode != Godot.Key.None ? key.Keycode : key.PhysicalKeycode;
        switch (code)
        {
            case Godot.Key.Q:
                _rollCounterclockwise = key.Pressed;
                break;
            case Godot.Key.E:
                _rollClockwise = key.Pressed;
                break;
            case Godot.Key.Z when key.Pressed && !key.Echo && _hold is not null:
                _hold.Reset();
                Apply();
                break;
            case Godot.Key.Plus or Godot.Key.Equal or Godot.Key.KpAdd when key.Pressed && _hold is not null:
                _hold.ZoomStep(true);
                Apply();
                break;
            case Godot.Key.Minus or Godot.Key.KpSubtract when key.Pressed && _hold is not null:
                _hold.ZoomStep(false);
                Apply();
                break;
            case Godot.Key.Right or Godot.Key.Space when key.Pressed && !key.Echo && _stepper is not null:
                _stepper.Next();
                ShowStage();
                break;
            case Godot.Key.Left when key.Pressed && !key.Echo && _stepper is not null:
                _stepper.Previous();
                ShowStage();
                break;
        }
    }

    /// <summary>The hold: how the part is turned and how far the camera is from it.</summary>
    public HandHold Hold => _hold ?? throw new InvalidOperationException("no part is open yet");

    /// <summary>The camera that looks at the part.</summary>
    public Camera3D Camera => _camera ?? throw new InvalidOperationException("no part is open yet");

    // Shows what the hold says: the part turned as it is, and the camera at its distance, with the range the close view gives it.
    private void Apply()
    {
        _pivot!.Basis = _hold!.Orientation;
        var distance = (float)_hold.Distance;
        _camera!.Position = new Vector3(0, 0, distance);
        // The depth range is the close view's own (HandView's constants), so the bench shows what the game shows, including any faces of a model that fight for the same depth.
        _camera.Near = _size.Length() * Half * HandView.NearShare;
        _camera.Far = distance * HandView.FarMultiple;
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

    // Puts the part's middle on the pivot and the eye in front of it, as the game's close view does (no floor: the part turns all the way round).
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
        _size = bounds.Size;
        GetNode<MeshInstance3D>("Bench/Floor").Visible = false;
        var world = GetNode<WorldEnvironment>("Bench/Environment");
        world.Environment = (Godot.Environment)world.Environment.Duplicate();
        world.Environment.BackgroundColor = Backdrop;
        _camera = GetNode<Camera3D>("Bench/Camera");
        _camera.Rotation = Vector3.Zero;
        GetNode<Outlines>("Bench/Outlines").Watch(_camera, null);
    }
}
