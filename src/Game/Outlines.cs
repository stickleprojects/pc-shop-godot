using Godot;

namespace PcShop.Game;

/// <summary>
/// Black edges round the parts (R9): a full-screen quad in front of the camera runs
/// shaders/outline.gdshader, which reads the depth buffer and darkens the pixels along every
/// silhouette and every sharp valley, one pixel wide. The quad switches off while the view is being dragged
/// (<see cref="CameraRig.Dragging"/>) and back on after.
/// </summary>
public partial class Outlines : Node
{
    private const string ShaderPath = "res://shaders/outline.gdshader";

    private ShaderMaterial? _material;
    private MeshInstance3D? _quad;
    private CameraRig? _camera;

    /// <summary>True while the edges are drawn.</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>The quad that draws the edges (a child of the camera); null before the camera is given.</summary>
    public MeshInstance3D? Quad => _quad;

    /// <summary>Gives the camera the edges are drawn for, and whose drags switch them off.</summary>
    public void Watch(CameraRig camera)
    {
        _camera = camera;
        if (_quad is not null)
        {
            return;
        }

        _quad = new MeshInstance3D
        {
            Name = "OutlinePass",
            Mesh = new QuadMesh { Size = new Vector2(2, 2) },
            MaterialOverride = EnsureMaterial(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            // The quad is placed by its shader, not where the camera could cull it.
            CustomAabb = new Aabb(new Vector3(-1000, -1000, -1000), new Vector3(2000, 2000, 2000)),
        };
        camera.AddChild(_quad);
    }

    public override void _Ready() => EnsureMaterial();

    public override void _Process(double delta)
    {
        if (_camera is not null)
        {
            SetVisible(!_camera.Dragging);
        }

        if (Highlighted is not null && IsInstanceValid(Highlighted))
        {
            // The case turns, so the part's transform changes from frame to frame.
            ApplyHighlightBox(EnsureMaterial(), Highlighted);
        }
    }

    /// <summary>The part whose edges are drawn in the highlight colour, or null.</summary>
    public Node3D? Highlighted { get; private set; }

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

    // The part's box in its own space (the union of its meshes' boxes), and the transform into that
    // space; the shader colours the edge pixels that lie inside it.
    private static void ApplyHighlightBox(ShaderMaterial material, Node3D part)
    {
        var inverse = part.GlobalTransform.AffineInverse();
        var meshes = new System.Collections.Generic.List<MeshInstance3D>();
        if (part is MeshInstance3D own)
        {
            meshes.Add(own);
        }

        foreach (var node in part.FindChildren("*", "MeshInstance3D", true, false))
        {
            meshes.Add((MeshInstance3D)node);
        }

        Aabb? box = null;
        foreach (var mesh in meshes)
        {
            var local = (inverse * mesh.GlobalTransform) * mesh.GetAabb();
            box = box is { } b ? b.Merge(local) : local;
        }

        if (box is not { } union)
        {
            return;
        }

        material.SetShaderParameter("highlight_to_local", new Projection(inverse));
        material.SetShaderParameter("highlight_min", union.Position);
        material.SetShaderParameter("highlight_max", union.End);
    }

    /// <summary>Switches the edges on or off.</summary>
    public void SetVisible(bool visible)
    {
        Visible = visible;
        EnsureMaterial().SetShaderParameter("enabled", visible);
    }

    private ShaderMaterial EnsureMaterial() =>
        _material ??= new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
}
