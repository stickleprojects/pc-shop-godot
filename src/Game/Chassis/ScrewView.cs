using System;
using System.Linq;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Game.Parts;
using PcShop.Game.Workbench;
using PcShop.Presentation;

namespace PcShop.Game.Chassis;

/// <summary>
/// One screw on the case: its <see cref="ScrewState"/>, and the turn and withdrawal that show it. It is a
/// child of the screw's model root (the labelled node at a <c>screw.M3.nn</c> point), and moves that root.
/// </summary>
public partial class ScrewView : Node
{
    /// <summary>The name this node has under the screw's root.</summary>
    public const string NodeName = "ScrewView";

    // The screw's axis is +Y in Blender (the way it backs out of the case's rear lip), which glTF turns into -Z.
    private static readonly Vector3 Outward = new(0, 0, -1);

    /// <summary>The group the empty screw holes are in.</summary>
    public const string HoleGroup = "screw_holes";

    private const string HoleName = "ScrewHole";
    private const string HoleLabel = "Screw hole";
    private const float HoleRadius = 0.003f;
    private const float HoleRise = 0.0004f;
    private const float HoleThickness = 0.0002f;

    // Enough sides for the disc to look round at the size a hole is seen.
    private const int HoleSegments = 12;

    // A quarter of a turn, in radians: lays the cylinder (whose axis is Y) on its side to face along the screw's axis.
    private const float QuarterTurn = Mathf.Pi / 2;

    // Near black, a touch blue: the dark of a hole in the lip, with no light on it (the material is unshaded).
    private static readonly Color HoleColour = new(0.03f, 0.03f, 0.04f);

    private Node3D? _screw;
    private Node3D? _hole;
    private readonly ScrewDrop _drop = new();
    private Vector3 _dropFrom;

    /// <summary>True for a second view on a screw that another view drives (a card of another model in the same connector): it shows the state every frame and takes no part in the tray.</summary>
    public bool FollowsState { get; init; }

    /// <summary>How far the screw is undone.</summary>
    public ScrewState State { get; private set; } = null!;

    /// <summary>The screw's model root, which turns and moves.</summary>
    public Node3D Screw => _screw!;

    /// <summary>The node of the screw's model that carries its label (the picker's name for the part); it is the screw's root or a mesh under it.</summary>
    public Node3D Labelled
    {
        get
        {
            if (ModelData.ParseLabel(ModelExtras.Of(_screw!)).IsValid)
            {
                return _screw!;
            }

            return _screw!.FindChildren("*", "Node3D", true, false).Cast<Node3D>()
                .FirstOrDefault(n => ModelData.ParseLabel(ModelExtras.Of(n)).IsValid) ?? _screw;
        }
    }

    /// <summary>Says whether the cover is fully on the case: a hole only shows then, since the screws go through the cover's lip.</summary>
    public Func<bool> CoverClosed { get; set; } = () => true;

    /// <summary>The empty hole's node (a dark disc on the lip at the screw's point), shown only while the screw is out.</summary>
    public Node3D Hole => _hole!;

    /// <summary>Where the screw lands (a world position): the tray as the camera sees it. Null means no tray to fly to, and the screw lands at once.</summary>
    public Func<Vector3>? DropTarget { get; set; }

    /// <summary>Raised when a screw that came out has landed in the tray (the tray's count goes up then).</summary>
    public event Action? Landed;

    /// <summary>True while the screw that came out is still falling to the tray.</summary>
    public bool IsDropping => _drop.IsFalling;

    /// <summary>Gives the view its screw and its state.</summary>
    public void Setup(Node3D screw, ScrewState state)
    {
        _screw = screw;
        State = state;
        Name = NodeName;
        _hole = MakeHole();
        screw.GetParent().AddChild(_hole);
        _hole.Visible = false;
        _drop.Landed += OnLanded;
    }

    public override void _Process(double delta)
    {
        if (FollowsState)
        {
            Apply();
            return;
        }

        ShowHole();
        if (!_drop.IsFalling)
        {
            return;
        }

        _drop.Advance(delta);
        if (_drop.IsFalling && DropTarget is { } target)
        {
            _screw!.GlobalPosition = _dropFrom.Lerp(target(), (float)_drop.Along);
        }
    }

    /// <summary>Sends the screw that has just come out on its way to the tray; it lands (and the tray counts it) a moment later.</summary>
    public void StartDrop()
    {
        _dropFrom = _screw!.GlobalPosition;
        _drop.Start(DropTarget is not null);
    }

    private void OnLanded()
    {
        _screw!.Visible = false;
        Landed?.Invoke();
    }

    // A flat dark disc on the lip's outer face, facing outwards: where a screw that is out left a hole.
    private static MeshInstance3D MakeHole()
    {
        var disc = new MeshInstance3D
        {
            Name = HoleName,
            Mesh = new CylinderMesh
            {
                TopRadius = HoleRadius,
                BottomRadius = HoleRadius,
                Height = HoleThickness,
                RadialSegments = HoleSegments,
                Rings = 1,
            },
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = HoleColour,
            },
            // a cylinder's axis is Y; the hole faces the way the screw backs out
            Basis = new Basis(Vector3.Right, QuarterTurn),
            Position = Outward * HoleRise,
        };
        // the picker reads a part's name from its "extras", as the models' own nodes carry
        disc.SetMeta("extras", new Godot.Collections.Dictionary { { "label", HoleLabel } });
        disc.AddToGroup(HoleGroup);
        return disc;
    }

    private void ShowHole() => _hole!.Visible = State.HoleShown(CoverClosed());

    /// <summary>The view of the screw whose empty hole is <paramref name="hole"/> (the picked part), or null when it is not a hole.</summary>
    public static ScrewView? OfHole(Node hole) =>
        hole.IsInGroup(HoleGroup) && hole.GetParent().GetNodeOrNull<Node3D>("Screw") is { } screw ? Of(screw) : null;

    /// <summary>The view of the screw whose model root is <paramref name="screw"/>, or null.</summary>
    public static ScrewView? Of(Node screw) => screw.GetNodeOrNull<ScrewView>(NodeName);

    /// <summary>The view of the screw (a case screw or the card's bracket screw) that <paramref name="node"/> belongs to (the picked part may be a mesh inside the screw's model), or null.</summary>
    public static ScrewView? Containing(Node node)
    {
        for (Node? at = node; at is not null; at = at.GetParent())
        {
            if (at.IsInGroup(Bench.ScrewGroup) || at.IsInGroup(BenchProps.BracketScrewGroup))
            {
                return Of(at);
            }
        }

        return null;
    }

    /// <summary>Puts the screw's turn and withdrawal where the state says; a screw that is out disappears.</summary>
    public void Apply()
    {
        if (IsDropping)
        {
            // on its way to the tray: the flight, not the state, moves it
            ShowHole();
            return;
        }

        _screw!.Basis = new Basis(Outward, (float)State.TurnRadians);
        _screw.Position = Outward * (float)State.Withdrawal;
        _screw.Visible = State.IsVisible;
        ShowHole();
    }
}
