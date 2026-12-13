using Godot;

namespace PcShop.Game;

/// <summary>
/// Black edges round the parts (R9): every mesh surface under the nodes given to <see cref="AddTo"/>
/// gets an inverted-hull pass (shaders/outline.gdshader) as the next pass of its own copy of its
/// material. One shared shader material draws them all, so it can switch them all off while the
/// view is being dragged (<see cref="CameraRig.Dragging"/>) and back on after.
/// </summary>
public partial class Outlines : Node
{
    private const string ShaderPath = "res://shaders/outline.gdshader";

    private ShaderMaterial? _hull;
    private CameraRig? _camera;

    /// <summary>True while the edges are drawn.</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Gives the node whose drags switch the edges off.</summary>
    public void Watch(CameraRig camera) => _camera = camera;

    public override void _Ready() => EnsureHull();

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
        EnsureHull().SetShaderParameter("enabled", visible);
    }

    /// <summary>Gives every mesh surface at or under <paramref name="root"/> an outline; safe to call again.</summary>
    public void AddTo(Node root)
    {
        var hull = EnsureHull();
        foreach (var node in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            Outline((MeshInstance3D)node, hull);
        }

        if (root is MeshInstance3D own)
        {
            Outline(own, hull);
        }
    }

    private static void Outline(MeshInstance3D mesh, ShaderMaterial hull)
    {
        if (mesh.Mesh is null)
        {
            return;
        }

        mesh.MaterialOverlay = hull;
    }

    private ShaderMaterial EnsureHull() =>
        _hull ??= new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
}
