using Godot;

namespace PcShop.Game;

/// <summary>
/// Black edges round the parts (R9): a full-screen quad in front of the camera runs
/// shaders/outline.gdshader, which reads the depth buffer and darkens the pixels along every
/// silhouette and crease, one pixel wide. The quad switches off while the view is being dragged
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
