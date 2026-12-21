using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Parts;
using PcShop.Domain.Parts;

namespace PcShop.Game.Workbench;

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

    // The nearest the held part's camera may be to it, as a share of the part's size, so a part is never cut by the near plane.
    public const float NearShare = 0.02f;

    // The furthest the held part's camera sees, as a multiple of the distance to the part.
    public const float FarMultiple = 4f;

    private SubViewport? _viewport;
    private Camera3D? _camera;
    private Outlines? _outlines;
    private Node3D? _pivot;
    private CanvasLayer? _blurLayer;
    private CanvasLayer? _partLayer;
    private Node3D? _held;
    private HandHold? _hold;
    private Bench? _bench;
    private PartPicker? _picker;
    private Hud? _hud;
    private Node3D? _original;
    private readonly List<(VisualInstance3D Visual, uint Layers)> _takenOut = new();
    private Vector2? _pressAt;
    private bool _wandered;
    private bool _pressedOnPart;
    private UnitId? _heldUnit;

    // What is held down while a part is held: the buttons that turn (left) and zoom (right), and the keys that roll (Q counterclockwise, E clockwise).
    private readonly HeldControls _controls = new();
    private Vector3 _heldSize;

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

    /// <summary>Gives the view what it works with (the bench does this when it is ready).</summary>
    /// <param name="bench">The bench: where a part is (in the case, in the parts box, or loose) comes from its nodes.</param>
    /// <param name="picker">Finds the part under the pointer, and is put to rest while a part is held.</param>
    /// <param name="hud">Its panels are put away while a part is held, and a refusal shows on its message line.</param>
    /// <param name="cards">Says when a card pulled from its slot has landed in the parts box, which is picked up for a look at once.</param>
    public void Setup(Bench bench, PartPicker picker, Hud hud, CardView cards)
    {
        _bench = bench;
        _picker = picker;
        _hud = hud;
        cards.PulledOut += model => Take(model, PartPlace.Box);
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
        outlines.SetCloseUp();
        _outlines = outlines;
    }

    // Input comes here first (this is the last node of the main scene). Nothing is taken while no part is held, so the bench, the cards and the camera see it all.
    // While one is held, every mouse event and the keys the held part uses are taken: the case, the cover, the switch and the panels see nothing, and Esc puts the part
    // down without opening the menu. The machine, the sounds and the monitor run from _Process, so they carry on.
    public override void _Input(InputEvent @event)
    {
        if (_bench is null)
        {
            return;
        }

        var taken = IsOpen ? WhileHeld(@event) : WhileFree(@event);
        if (taken)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    // A click with the hand on a part (a press and a release that stay within the wobble) picks it up if it can be; a press that wanders is a drag, which belongs to whoever drags.
    private bool WhileFree(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } button:
                _pressAt = button.Position;
                _wandered = false;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                if (EndClick(button.Position))
                {
                    ClickWithHand(button.Position);
                }

                break;
            case InputEventMouseMotion motion:
                Wander(motion.Position);
                break;
        }

        return false;
    }

    private void ClickWithHand(Vector2 at)
    {
        // a click that drops the part in the hand (after a refused drop) is not a click on whatever lies under it
        if (GetTree().Paused || GetViewport().GuiGetHoveredControl() is not null || _bench!.Cards.Carry.Carried is not null)
        {
            return;
        }

        // a screw or its hole is the screwdriver's, never a part to pick up
        if (_picker!.PickAt(at, out _) is not { } part || ScrewView.Containing(part) is not null || ScrewView.OfHole(part) is not null)
        {
            return;
        }

        // a cable is never taken in the hand: a click on it starts a plug or an unplug (CableMouse)
        if (Things.KindOf(part) == ThingKind.Cable)
        {
            return;
        }

        // only the tool that works on the thing picks it up (the hand, for a card)
        if (!ToolUse.Acts(_hud!.Toolbar.State.Selected, Things.KindOf(part)))
        {
            return;
        }

        // the case in its place is not a part to pick up for a look: a click on any of its walls (the cover, the front) is not told "it must come out first"
        var place = PlaceOf(part);
        if (place == PartPlace.Fitted && ViewableAt(part) == _bench!.CaseBody)
        {
            return;
        }

        Take(part, place);
    }

    /// <summary>
    /// Takes the part with the hidden id <paramref name="unit"/> out of the bin's list into the hand view, as a click on its model in the parts box does: with the hand, when no part is held
    /// and the game is not paused. A part that is not in the box is ignored.
    /// </summary>
    public void TakeFromBin(UnitId unit)
    {
        if (_bench is null || IsOpen || GetTree().Paused || !ToolUse.Acts(_hud!.Toolbar.State.Selected, ThingKind.Card))
        {
            return;
        }

        var box = _bench.Shop.Box;
        for (var index = 0; index < box.Count; index++)
        {
            if (box.At(index).Unit == unit)
            {
                Take(_bench.BoxView.Cards[index], PartPlace.Box);
                return;
            }
        }
    }

    private bool WhileHeld(InputEvent @event)
    {
        // the picker sees no input while a part is held: it is told where the pointer is, to name what is under it
        if (_picker is not null && @event is InputEventMouse mouse)
        {
            _picker.HeldPointer = mouse.Position;
        }

        switch (@event)
        {
            case InputEventKey key:
                return HeldKey(key);
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } button:
                _pressAt = button.Position;
                _wandered = false;
                _controls.Turning(true);
                _pressedOnPart = OnHeldPart(button.Position);
                return true;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                // a click on the background puts the part down; a press that wandered is a drag (it turned the part) and one on the part is not a click away
                _controls.Turning(false);
                if (EndClick(button.Position) && !_pressedOnPart)
                {
                    Close();
                }

                return true;
            case InputEventMouseButton button:
                if (_controls.Button(button, _hold!))
                {
                    Apply();
                }

                return true;
            case InputEventMouseMotion motion:
                Wander(motion.Position);
                _controls.Move(motion.Relative, _hold!);
                Apply();
                return true;
            default:
                return false;
        }
    }

    // The keys while a part is held: Esc puts it down, the hold's own keys are HeldControls', and the rest are left alone.
    private bool HeldKey(InputEventKey key)
    {
        var code = key.Keycode != Key.None ? key.Keycode : key.PhysicalKeycode;
        if (code == Key.Escape)
        {
            if (key.Pressed && !key.Echo)
            {
                Close();
            }

            return true;
        }

        if (!_controls.Key(key, _hold!))
        {
            return false;
        }

        Apply();
        return true;
    }

    // Q and E roll the part for as long as they are held down, at HandHold's steady speed.
    public override void _Process(double delta)
    {
        if (_hold is { IsHeld: true } && _controls.Roll(delta, _hold))
        {
            Apply();
        }
    }

    // Shows what the hold says: the part turned as it is, and the camera at its distance.
    private void Apply()
    {
        _pivot!.Basis = _hold!.Orientation;
        PlaceCamera((float)_hold.Distance, _heldSize);
    }

    // True when the pointer, released at <at>, ends a press that never left the wobble.
    private bool EndClick(Vector2 at)
    {
        var from = _pressAt;
        _pressAt = null;
        return from is { } pressed && PointerClick.IsClick(_wandered, pressed, at);
    }

    private void Wander(Vector2 at)
    {
        if (_pressAt is { } from)
        {
            _wandered = PointerClick.HasWandered(_wandered, from, at);
        }
    }

    // True when the eye sees the held part at the frame position <at>.
    private bool OnHeldPart(Vector2 at) => PartPicker.RayMeets(_held!, _camera!.ProjectRayOrigin(at), _camera.ProjectRayNormal(at));

    /// <summary>
    /// Holds up a copy of <paramref name="part"/>, in the middle of the picture with the whole of it in view, and blurs the bench behind it. The original
    /// and the rest of the bench are left as they are: <see cref="TakeUp"/> is what puts the original away and the bench to rest.
    /// </summary>
    public void Open(Node3D part, PartPlace place = PartPlace.Bench)
    {
        Close();
        var copy = (Node3D)part.Duplicate();
        copy.Visible = true;
        copy.Transform = Transform3D.Identity;
        // the original is often highlighted when it is picked up, and the copy would keep that yellow tint for as long as it is held
        foreach (var mesh in PartPicker.MeshesOf(copy))
        {
            mesh.MaterialOverlay = null;
        }

        _pivot!.Basis = Basis.Identity;
        _pivot.AddChild(copy);

        var box = Box(copy);
        copy.Position = -box.GetCenter();
        _hold = new HandHold(place, part.GlobalTransform, box.Size, _camera!.Fov, StartTurnOf(part));
        _heldSize = box.Size;
        Apply();

        _held = copy;
        _blurLayer!.Visible = true;
        _partLayer!.Visible = true;
        _viewport!.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
    }

    /// <summary>
    /// Puts the held copy away and shows the bench as it was: the original is back in the picture, the panels are shown and the picker looks again.
    /// Returns where the part was picked up from and how it lay there, or null when nothing was held.
    /// </summary>
    public HandBack? Close()
    {
        if (_held is null)
        {
            return null;
        }

        _pivot!.RemoveChild(_held);
        _held.QueueFree();
        _held = null;
        _blurLayer!.Visible = false;
        _partLayer!.Visible = false;
        _viewport!.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        foreach (var (visual, layers) in _takenOut)
        {
            if (IsInstanceValid(visual))
            {
                visual.Layers = layers;
            }
        }

        _takenOut.Clear();
        _original = null;
        if (_picker is not null)
        {
            _picker.Held = null;
            _picker.Suspended = false;
        }

        if (_hud is not null)
        {
            _hud.PanelsShown = true;
        }

        _pressAt = null;
        _controls.Release();
        if (_heldUnit is { } unit)
        {
            // the part keeps the turn the player gave it, wherever it goes next (R8)
            _bench!.Turns.Keep(unit, _hold!.Orientation);
            _heldUnit = null;
            _bench!.Cards.Refresh();
        }

        var back = _hold!.PutDown();
        _hold = null;
        return back;
    }

    /// <summary>
    /// Picks <paramref name="part"/> up from <paramref name="place"/> for a close look: a copy is held up (<see cref="Open"/>), the original is taken out of the
    /// camera's and the lights' layers (never hidden with <c>Visible</c>, which the card view sets again whenever the machine changes), the bench's
    /// panels are put away and the picker is put to rest.
    /// </summary>
    public void TakeUp(Node3D part, PartPlace place)
    {
        Open(part, place);
        TakeUps++;
        _original = part;
        foreach (var visual in VisualsOf(part))
        {
            _takenOut.Add((visual, visual.Layers));
            visual.Layers = 0;
        }

        if (_picker is not null)
        {
            _picker.Suspended = true;
            _picker.Held = new HeldLook(_held!, _camera!, _outlines!);
        }

        if (_hud is not null)
        {
            _hud.PanelsShown = false;
        }
    }

    /// <summary>How many times a part has been picked up since the game started (a count the first-job test reads).</summary>
    public int TakeUps { get; private set; }

    /// <summary>Where the part held was picked up from, or null when none is held.</summary>
    public PartPlace? HeldFrom => _hold?.Place;

    /// <summary>The part that was picked up (the bench's own node), or null when none is, or when the copy was opened with <see cref="Open"/> alone.</summary>
    public Node3D? Original => _original;

    private static IEnumerable<VisualInstance3D> VisualsOf(Node3D part)
    {
        var visuals = part.FindChildren("*", nameof(VisualInstance3D), true, false).OfType<VisualInstance3D>();
        return part is VisualInstance3D own ? visuals.Prepend(own) : visuals;
    }

    /// <summary>How a part is turned when the close view first holds it: the <c>hand.view</c> of the viewable part (the node itself, above it or below it); a part with none comes up as it is. The test bench's window holds a part at the same angle through this.</summary>
    /// <param name="part">The part's node, or the model it is in.</param>
    public static Vector3 StartTurnOf(Node part) =>
        ViewableAt(part) is { } viewable && ModelData.ParseHandView(ModelExtras.Of(viewable)) is { IsValid: true } turn ? turn.Value : Vector3.Zero;

    // The part marked viewable (it carries hand.view): the node itself or the nearest one above it (a click lands on a part inside a model), or else the first
    // one below it (a model that is handed over whole, as the card view hands over the card it has put in the box); null when there is none.
    private static Node3D? ViewableAt(Node? node)
    {
        if (node is null)
        {
            return null;
        }

        for (var up = node; up is not null; up = up.GetParent())
        {
            if (IsViewable(up))
            {
                return (Node3D)up;
            }
        }

        return node.FindChildren("*", nameof(Node3D), true, false).OfType<Node3D>().FirstOrDefault(IsViewable);
    }

    private static bool IsViewable(Node node) => node is Node3D && ModelData.ParseHandView(ModelExtras.Of(node)).IsValid;

    // Where a part is, from the scene: under the case it is fitted, under the parts box it is in the box, anywhere else it is loose on the bench.
    private PartPlace PlaceOf(Node part)
    {
        if (_bench!.Turntable.IsAncestorOf(part))
        {
            return PartPlace.Fitted;
        }

        return _bench.PartsBox.IsAncestorOf(part) ? PartPlace.Box : PartPlace.Bench;
    }

    // Asks the pick-up rule about the viewable part at or above <at>; a part that can be held is picked up, one that cannot says why, and one that is not viewable is ignored.
    private void Take(Node at, PartPlace place)
    {
        var viewable = ViewableAt(at);
        var outcome = PickUp.Check(viewable is not null, place);
        if (PickUp.RefusalFor(outcome) is { } refusal)
        {
            _hud!.Message.ShowRefusal(refusal);
        }

        if (outcome == PickUpOutcome.Holds)
        {
            TakeUp(viewable!, place);
            var inBox = place == PartPlace.Box ? _bench!.BoxView.IndexOf(at) : -1;
            _heldUnit = inBox >= 0 ? _bench!.Shop.Box.At(inBox).Unit : null;
        }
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

    // The camera looks down the part's own axis from the distance the hold gives (HandHold decides it; it starts at the furthest, where the part fits the picture whatever its turn).
    private void PlaceCamera(float distance, Vector3 size)
    {
        _camera!.Position = new Vector3(0, 0, distance);
        _camera.Near = size.Length() * Half * NearShare;
        _camera.Far = distance * FarMultiple;
    }
}
