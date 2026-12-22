using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Game.Workbench;

namespace PcShop.Game.Display;

/// <summary>
/// Black edges round the parts (R9): a full-screen quad in front of the camera runs
/// shaders/outline.gdshader, which reads the depth buffer and darkens the pixels along every
/// silhouette and every sharp valley, one pixel wide. The quad switches off while the view is being dragged
/// (<see cref="CameraRig.Dragging"/>) and back on after.
/// </summary>
public partial class Outlines : Node
{
    private const string ShaderPath = "res://shaders/outline.gdshader";

    // The shader places the quad in clip space, whose axes run from one negative unit to one positive unit: a quad of this size covers the screen.
    private static readonly Vector2 ClipSpaceSize = new(2, 2);

    // The quad is placed by its shader, not where the camera could cull it, so its culling box is made far bigger than any
    // scene, centred on the origin.
    private static readonly Aabb NeverCulled = new(new Vector3(-1000, -1000, -1000), new Vector3(2000, 2000, 2000));

    /// <summary>The colour of a hovered part's edges; the bin's border takes it when it is hovered.</summary>
    public static readonly Color HighlightColour = new(1f, 0.85f, 0.2f);

    /// <summary>The most boxes a hovered part is outlined by (the card has a mesh for each of its chips and its connector); the shader's arrays are this long.</summary>
    public const int MaxBoxes = 16;

    private ShaderMaterial? _material;
    private MeshInstance3D? _quad;
    private IReadOnlyList<Aabb> _boxes = System.Array.Empty<Aabb>();
    private System.Func<bool>? _dragging;

    /// <summary>True while the edges are drawn.</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>The quad that draws the edges (a child of the camera); null before the camera is given.</summary>
    public MeshInstance3D? Quad => _quad;

    /// <summary>Gives the camera the edges are drawn for, and the question that says when its view is being dragged (the edges are off while it is); null for a view that is never dragged.</summary>
    public void Watch(Camera3D camera, System.Func<bool>? dragging)
    {
        _dragging = dragging;
        if (_quad is not null)
        {
            return;
        }

        _quad = new MeshInstance3D
        {
            Name = "OutlinePass",
            Mesh = new QuadMesh { Size = ClipSpaceSize },
            MaterialOverride = EnsureMaterial(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = NeverCulled,
        };
        camera.AddChild(_quad);
    }

    /// <summary>
    /// For a part held close, whose small pieces stand side by side: the margin round a highlighted piece shrinks with the distance all the way, as a pixel
    /// does, and the line where one piece stands on another is the upper one's, so a capacitor by the gold contacts is not coloured with them.
    /// </summary>
    public void SetCloseUp() => EnsureMaterial().SetShaderParameter("highlight_close_up", true);

    public override void _Ready() => EnsureMaterial();

    public override void _Process(double delta)
    {
        if (_dragging is not null)
        {
            SetVisible(!_dragging());
        }

        if (Highlighted is not null && IsInScene(Highlighted))
        {
            // The case turns, so the part's transform changes from frame to frame.
            ApplyHighlightBox(EnsureMaterial(), Highlighted);
        }
    }

    /// <summary>The part whose edges are drawn in the highlight colour, or null.</summary>
    public Node3D? Highlighted { get; private set; }

    /// <summary>True when the world point <paramref name="world"/> lies inside one of the boxes the hovered part's edges are drawn in (the shader adds a small margin to each).</summary>
    public bool Claims(Vector3 world)
    {
        if (Highlighted is null || !IsInScene(Highlighted))
        {
            return false;
        }

        var local = Highlighted.GlobalTransform.AffineInverse() * world;
        return _boxes.Any(box => box.HasPoint(local));
    }

    /// <summary>Draws the edges round <paramref name="part"/> (and the meshes under it) in the highlight colour; null for none.</summary>
    public void SetHighlight(Node3D? part)
    {
        Highlighted = part;
        var material = EnsureMaterial();
        material.SetShaderParameter("highlight_on", part is not null);
        if (part is not null)
        {
            ApplyHighlightBox(material, part);
        }
    }

    // A part under the pointer can leave the scene before the picker hears of it (a cable removed by the click), and reading where it is then is an engine error.
    private static bool IsInScene(Node3D part) => IsInstanceValid(part) && part.IsInsideTree();

    // The part's boxes in its own space (one per mesh of its own, at most MaxBoxes), and the transform into that
    // space; the shader colours the edge pixels that lie inside any of them.
    private void ApplyHighlightBox(ShaderMaterial material, Node3D part)
    {
        var inverse = part.GlobalTransform.AffineInverse();
        var boxes = PartPicker.OwnMeshes(part).Select(mesh => (inverse * mesh.GlobalTransform) * mesh.GetAabb()).ToList();
        if (boxes.Count == 0)
        {
            return;
        }

        var clustered = CaseBounds.Cluster(boxes, MaxBoxes);
        _boxes = clustered;
        var mins = new Vector3[MaxBoxes];
        var maxes = new Vector3[MaxBoxes];
        for (var i = 0; i < clustered.Count; i++)
        {
            mins[i] = clustered[i].Position;
            maxes[i] = clustered[i].End;
        }

        material.SetShaderParameter("highlight_to_local", new Projection(inverse));
        material.SetShaderParameter("highlight_min", mins);
        material.SetShaderParameter("highlight_max", maxes);
        material.SetShaderParameter("highlight_count", clustered.Count);
    }

    /// <summary>The boxes, in world space, whose edges are drawn in the highlight colour as the slots a held part can go in (the hint); at most <see cref="MaxBoxes"/>.</summary>
    public IReadOnlyList<Aabb> SlotBoxes { get; private set; } = System.Array.Empty<Aabb>();

    /// <summary>Draws the edges inside each of <paramref name="boxes"/> (world space) in the highlight colour, as the lit slots of a held part; an empty list lights none.</summary>
    public void SetSlots(IReadOnlyList<Aabb> boxes)
    {
        var lit = boxes.Take(MaxBoxes).ToList();
        SlotBoxes = lit;
        var mins = new Vector3[MaxBoxes];
        var maxes = new Vector3[MaxBoxes];
        for (var i = 0; i < lit.Count; i++)
        {
            mins[i] = lit[i].Position;
            maxes[i] = lit[i].End;
        }

        var material = EnsureMaterial();
        material.SetShaderParameter("slot_min", mins);
        material.SetShaderParameter("slot_max", maxes);
        material.SetShaderParameter("slot_count", lit.Count);
    }

    /// <summary>Switches the edges on or off.</summary>
    public void SetVisible(bool visible)
    {
        Visible = visible;
        EnsureMaterial().SetShaderParameter("enabled", visible);
    }

    private ShaderMaterial EnsureMaterial() =>
        _material ??= NewMaterial();

    private static ShaderMaterial NewMaterial()
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
        material.SetShaderParameter("highlight_colour", HighlightColour);
        return material;
    }
}
