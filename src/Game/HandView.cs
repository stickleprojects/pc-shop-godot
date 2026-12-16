using System.Linq;
using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The hand view (0018): a part held up to look at, drawn large over a softly blurred bench. The part is a copy of the
/// bench's node in a second, small 3D scene (a <see cref="SubViewport"/> with its own world and a transparent background) at the
/// game's own frame size, so it is drawn with the same retro look as the bench. From back to front the picture is: the bench, still
/// running; a full-screen blur of it (shaders/blur.gdshader, which reads only what is behind it, so it never touches the part);
/// the part's picture; then the HUD and the palette pass above, as for the bench. The part's outlines come from the
/// outline shader, which reads the second viewport's own depth.
/// </summary>
public partial class HandView : Node
{
    private const string BlurShaderPath = "res://shaders/blur.gdshader";

    // Canvas layers, back to front, below the HUD (layer 5) and the palette pass (RetroLook's layer).
    private const int BlurLayer = 1;
    private const int PartLayer = 2;

    // The middle of a range: half a size is from the middle to a side, and half a field of view is from the view's axis to its edge.
    private const float Half = 0.5f;

    // How a card comes up: a quarter turn about the upright axis, so its chip side (the card model's +X) faces the player, where on the bench it lies flat.
    private static readonly Basis CardTurn = Basis.FromEuler(new Vector3(0, -Mathf.Pi * Half, 0));

    // The nearest the held part's camera may be to it, as a share of the part's size, so a part is never cut by the near plane.
    private const float NearShare = 0.02f;

    // The furthest the held part's camera sees, as a multiple of the distance to the part.
    private const float FarMultiple = 4f;

    private SubViewport? _viewport;
    private Camera3D? _camera;
    private Node3D? _pivot;
    private CanvasLayer? _blurLayer;
    private CanvasLayer? _partLayer;
    private Node3D? _held;

    /// <summary>True while a part is held up.</summary>
    public bool IsOpen => _held is not null;

    /// <summary>The second 3D scene the part is drawn in; its size is the game's frame size.</summary>
    public SubViewport Viewport => _viewport!;

    /// <summary>The camera that looks at the part.</summary>
    public Camera3D Camera => _camera!;

    /// <summary>The node the part hangs from, in the middle of the part and turned as the part is.</summary>
    public Node3D Pivot => _pivot!;

    /// <summary>The copy of the part that is held; null when nothing is.</summary>
    public Node3D? Held => _held;

    /// <summary>True while the bench behind the part is blurred.</summary>
    public bool Blurred
    {
        get => _blurLayer!.Visible;
        set => _blurLayer!.Visible = value && IsOpen;
    }

    public override void _Ready()
    {
        var size = new Vector2I(
            (int)ProjectSettings.GetSetting("display/window/size/viewport_width"),
            (int)ProjectSettings.GetSetting("display/window/size/viewport_height"));
        _viewport = new SubViewport
        {
            Name = "PartViewport",
            Size = size,
            OwnWorld3D = true,
            TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
        };
        AddChild(_viewport);
        SetUpWorld(_viewport);

        _blurLayer = new CanvasLayer { Name = "Blur", Layer = BlurLayer, Visible = false };
        var blur = new ColorRect
        {
            Material = new ShaderMaterial { Shader = GD.Load<Shader>(BlurShaderPath) },
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        blur.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _blurLayer.AddChild(blur);
        AddChild(_blurLayer);

        _partLayer = new CanvasLayer { Name = "Part", Layer = PartLayer, Visible = false };
        var picture = new TextureRect
        {
            Texture = _viewport.GetTexture(),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        };
        picture.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _partLayer.AddChild(picture);
        AddChild(_partLayer);
    }

    // The part's world: the bench's own lights and surroundings, copied so they have one source, a camera, and the outline pass.
    private void SetUpWorld(SubViewport viewport)
    {
        var surroundings = GetNode<WorldEnvironment>("../Environment").Environment.Duplicate() as Environment
            ?? throw new System.InvalidOperationException("the bench has no environment to copy");
        // the picture is transparent where nothing is drawn: the bench shows through there
        surroundings.BackgroundMode = Environment.BGMode.ClearColor;
        viewport.AddChild(new WorldEnvironment { Environment = surroundings });
        foreach (var light in new[] { "KeyLight", "FillLight" })
        {
            viewport.AddChild(GetNode<Node>("../" + light).Duplicate());
        }

        var bench = GetNode<Camera3D>("../Camera");
        _camera = new Camera3D { Name = "PartCamera", Fov = bench.Fov, Current = true };
        viewport.AddChild(_camera);
        _pivot = new Node3D { Name = "Pivot" };
        viewport.AddChild(_pivot);

        var outlines = new Outlines { Name = "PartOutlines" };
        viewport.AddChild(outlines);
        outlines.Watch(_camera, null);
    }

    /// <summary>Holds up a copy of <paramref name="part"/>, in the middle of the picture with the whole of it in view, and blurs the bench behind it.</summary>
    public void Open(Node3D part)
    {
        Close();
        var copy = (Node3D)part.Duplicate();
        copy.Visible = true;
        copy.Transform = Transform3D.Identity;
        _pivot!.Basis = Basis.Identity;
        _pivot.AddChild(copy);

        var box = Box(copy);
        copy.Position = -box.GetCenter();
        _pivot.Basis = CardTurn;
        PlaceCamera(box.Size);

        _held = copy;
        _blurLayer!.Visible = true;
        _partLayer!.Visible = true;
        _viewport!.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
    }

    /// <summary>Puts the held copy away and shows the bench as it was.</summary>
    public void Close()
    {
        if (_held is null)
        {
            return;
        }

        _pivot!.RemoveChild(_held);
        _held.QueueFree();
        _held = null;
        _blurLayer!.Visible = false;
        _partLayer!.Visible = false;
        _viewport!.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
    }

    // The box of all the meshes of the part (and under it), in the world of the part's viewport.
    private static Aabb Box(Node3D part)
    {
        var meshes = part.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToList();
        if (part is MeshInstance3D own)
        {
            meshes.Add(own);
        }

        var boxes = meshes.Select(mesh => mesh.GlobalTransform * mesh.GetAabb()).ToList();
        return boxes.Count > 0 ? boxes.Aggregate((all, next) => all.Merge(next)) : throw new System.InvalidOperationException($"{part.Name} has no mesh to look at");
    }

    // The camera looks down the part's own axis from the furthest the part is held at (HandHold decides it): far enough that the part fits the picture, whatever its turn.
    private void PlaceCamera(Vector3 size)
    {
        var distance = (float)HandHold.LimitsFor(size, _camera!.Fov).Furthest;
        _camera.Position = new Vector3(0, 0, distance);
        _camera.Near = size.Length() * Half * NearShare;
        _camera.Far = distance * FarMultiple;
    }
}
