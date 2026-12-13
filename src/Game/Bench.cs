using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The main scene's root: puts the case on the bench, fits its cover and five screws from the named
/// points in the models, and gives the camera the limits the case model carries.
/// </summary>
public partial class Bench : Node3D
{
    private const string CasePointsName = "case_at_desktop";
    private const string CoverPath = "res://assets/models/cover.glb";
    private const string ScrewPointPrefix = "screw.M3.";
    private const string ScrewPath = "res://assets/models/screw_m3.glb";

    private Node3D? _turntable;
    private Node3D? _caseModel;
    private CameraRig? _camera;

    /// <summary>The group the cover is in.</summary>
    public const string CoverGroup = "cover";

    /// <summary>The group the screws are in.</summary>
    public const string ScrewGroup = "screws";

    /// <summary>The node that turns the case about its vertical axis.</summary>
    public Node3D Turntable => _turntable!;

    /// <summary>The case's own node (the Blender root of case_at_desktop), which carries its extras.</summary>
    public Node3D CaseBody => (Node3D)_caseModel!.FindChild(CasePointsName, true, false);

    public override void _Ready()
    {
        var benchModel = GetNode<Node3D>("BenchModel");
        _turntable = GetNode<Node3D>("Turntable");
        _caseModel = _turntable.GetNode<Node3D>("Case");
        _camera = GetNode<CameraRig>("Camera");

        var origin = (Node3D)benchModel.FindChild(ModelNames.ToGodotName("case_origin"), true, false);
        _turntable.GlobalPosition = origin.GlobalPosition;

        AttachCover();
        var screws = AttachScrews();
        var hud = GetNode<Hud>("Hud");
        hud.Tray.Setup(screws);
        ApplyModelData();

        var outlines = GetNode<Outlines>("Outlines");
        outlines.Watch(_camera);
        var picker = GetNode<PartPicker>("PartPicker");
        picker.Setup(this, _camera, hud, outlines);
        GetNode<Screwdriver>("Screwdriver").Setup(picker, hud);
    }

    /// <summary>Reads the case model's view limits again and gives them to the camera.</summary>
    public void ApplyModelData()
    {
        var parsed = ModelData.ParseView(ModelExtras.Of(CaseBody));
        if (!parsed.IsValid)
        {
            GD.PushError($"case_at_desktop: {parsed.Error}");
            return;
        }

        _camera!.Configure(_turntable!, CaseCentre(), parsed.Value);
    }

    // On the turntable's axis, half way up the case body: what the camera looks at.
    private Vector3 CaseCentre()
    {
        var low = float.MaxValue;
        var high = float.MinValue;
        foreach (var child in CaseBody.FindChildren("*", "MeshInstance3D", true, false))
        {
            var box = ((MeshInstance3D)child).GlobalTransform * ((MeshInstance3D)child).GetAabb();
            low = Mathf.Min(low, box.Position.Y);
            high = Mathf.Max(high, box.End.Y);
        }

        var axis = _turntable!.GlobalPosition;
        return new Vector3(axis.X, (low + high) / 2, axis.Z);
    }

    private void AttachCover()
    {
        var cover = GD.Load<PackedScene>(CoverPath).Instantiate<Node3D>();
        cover.Name = "Cover";
        cover.AddToGroup(CoverGroup);
        CaseBody.AddChild(cover);
    }

    // One screw at every named screw point on the case (screw.M3.01, ...); returns how many.
    private int AttachScrews()
    {
        var screw = GD.Load<PackedScene>(ScrewPath);
        var prefix = ModelNames.ToGodotName(ScrewPointPrefix);
        var hud = GetNode<Hud>("Hud");
        var hold = HoldSeconds();
        var count = 0;
        foreach (var node in CaseBody.FindChildren(prefix + "*", "Node3D", true, false))
        {
            var instance = screw.Instantiate<Node3D>();
            instance.Name = "Screw";
            instance.AddToGroup(ScrewGroup);
            node.AddChild(instance);
            var view = new ScrewView();
            instance.AddChild(view);
            view.Setup(instance, new ScrewState(hold));
            view.State.Removed += () => hud.Tray.Tray.Add();
            count++;
        }

        return count;
    }

    // How long a full hold takes: the project setting, or the default when it is missing or out of range.
    private static double HoldSeconds()
    {
        if (!ProjectSettings.HasSetting(ScrewState.HoldSetting))
        {
            return ScrewState.DefaultHoldSeconds;
        }

        var parsed = ScrewState.ParseHold((double)ProjectSettings.GetSetting(ScrewState.HoldSetting));
        if (parsed.IsValid)
        {
            return parsed.Value;
        }

        GD.PushError(parsed.Error);
        return ScrewState.DefaultHoldSeconds;
    }
}
