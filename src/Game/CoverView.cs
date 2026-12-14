using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The cover on the case (R13 to R15): drag it along its rails and it follows the pointer; with a screw
/// in it will not move but shakes and clicks; dragged past the end of its rails it is set aside on the
/// bench, and dragged back it slides on again. A press on the cover does not reach the camera, so it does
/// not turn the view (the rest of the bench and case still do).
/// </summary>
public partial class CoverView : Node
{
    /// <summary>The click the locked cover makes.</summary>
    public const string ClickPath = "res://assets/sounds/click.wav";

    // The way the cover slides off, in the case's own frame (the screws back out the same way).
    private static readonly Vector3 Outward = new(0, 0, -1);

    // Tuning of the feel, not model data.
    private const double ShakeSeconds = 0.25;
    private const double ShakeHertz = 28;
    private const float ShakeMetres = 0.004f;
    private const float RulerMetres = 0.1f;
    private const double MinPixelsPerMetre = 60;

    private PartPicker? _picker;
    private CameraRig? _camera;
    private Hud? _hud;
    private Node3D? _case;
    private Node3D? _cover;
    private Vector3 _asideAt;
    private bool _dragging;
    private bool _wasAside;
    private double _shakeAge = ShakeSeconds;
    private AudioStreamPlayer? _click;

    /// <summary>Where the cover is.</summary>
    public CoverState State { get; private set; } = null!;

    /// <summary>The cover's model root.</summary>
    public Node3D Cover => _cover!;

    /// <summary>True while the cover is shaking (a locked drag).</summary>
    public bool IsShaking => _shakeAge < ShakeSeconds;

    /// <summary>How many times the cover has started to shake.</summary>
    public int ShakeCount { get; private set; }

    /// <summary>How many times the click has been played.</summary>
    public int ClickCount { get; private set; }

    /// <summary>The player of the click sound.</summary>
    public AudioStreamPlayer Click => _click!;

    /// <summary>True while the player holds the left button on the cover.</summary>
    public bool Dragging => _dragging;

    /// <summary>How many screws are still in the case; set by the main scene.</summary>
    public System.Func<int> ScrewsIn { get; set; } = () => 0;

    /// <summary>Gives the cover what it works with (the main scene does this when it is ready).</summary>
    /// <param name="aside">Where the cover goes when set aside, in the case body's frame at the view's yaw of 0.</param>
    public void Setup(Node3D caseBody, Node3D cover, double travel, Vector3 aside, PartPicker picker, CameraRig camera, Hud hud)
    {
        _case = caseBody;
        _cover = cover;
        _asideAt = aside;
        State = new CoverState(travel);
        State.Changed += Place;
        State.Changed += FrameForCover;
        _picker = picker;
        _camera = camera;
        _hud = hud;
        _click = new AudioStreamPlayer { Name = "Click", Stream = GD.Load<AudioStream>(ClickPath) };
        AddChild(_click);
    }

    // The cover set aside has to be in view (R14): the eye eases out to the whole-bench zoom while it lies there, and back when it goes on again.
    private void FrameForCover()
    {
        if (State.IsAside == _wasAside)
        {
            return;
        }

        _wasAside = State.IsAside;
        if (_camera?.View is { } view)
        {
            if (_wasAside)
            {
                view.FrameWide();
            }
            else
            {
                view.FrameBack();
            }
        }
    }

    /// <summary>The cover's position in its parent's frame for a place along the rails.</summary>
    private Vector3 OnRails => Outward * (float)State.Position;

    public override void _Input(InputEvent @event)
    {
        if (_picker is null || _camera is null || _hud is null)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                OnButton(button);
                break;
            case InputEventMouseMotion motion when _dragging:
                OnMotion(motion);
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    private void OnButton(InputEventMouseButton button)
    {
        if (!button.Pressed)
        {
            _dragging = false;
            return;
        }

        if (GetTree().Paused || GetViewport().GuiGetHoveredControl() is not null)
        {
            return;
        }

        var part = _picker!.PickAt(button.Position, out _);
        if (part is null || !IsCover(part))
        {
            return;
        }

        _dragging = true;
        GetViewport().SetInputAsHandled();
    }

    private static bool IsCover(Node part)
    {
        for (Node? at = part; at is not null; at = at.GetParent())
        {
            if (at.IsInGroup(Bench.CoverGroup))
            {
                return true;
            }
        }

        return false;
    }

    private void OnMotion(InputEventMouseMotion motion)
    {
        var outcome = State.Drag(AlongRails(motion.Relative), ScrewsIn() > 0);
        if (outcome == CoverDragOutcome.Locked && !IsShaking)
        {
            _shakeAge = 0;
            ShakeCount++;
            ClickCount++;
            _click!.Play();
        }
    }

    // The drag in metres along the rails (positive is off the case): the motion projected on the rails as the eye sees them.
    private double AlongRails(Vector2 relative)
    {
        var rails = _case!.GlobalBasis * Outward;
        var from = _case.ToGlobal(Outward * (float)State.Position);
        var a = _camera!.UnprojectPosition(from);
        var b = _camera.UnprojectPosition(from + (rails * RulerMetres));
        var onScreen = b - a;
        var pixelsPerMetre = System.Math.Max(onScreen.Length() / RulerMetres, MinPixelsPerMetre);
        return onScreen.Length() < 0.001f ? 0 : relative.Dot(onScreen.Normalized()) / pixelsPerMetre;
    }

    public override void _Process(double delta)
    {
        if (_cover is null)
        {
            return;
        }

        if (IsShaking)
        {
            _shakeAge += delta;
        }

        Place();
    }

    // Puts the cover where the state says, with the shake on top.
    private void Place()
    {
        if (_cover is null)
        {
            return;
        }

        var shake = Vector3.Zero;
        if (IsShaking)
        {
            var fade = 1 - (_shakeAge / ShakeSeconds);
            shake = new Vector3((float)(Mathf.Sin(_shakeAge * ShakeHertz * Mathf.Tau) * fade) * ShakeMetres, 0, 0);
        }

        _cover.Position = (State.IsAside ? _asideAt : OnRails) + shake;
    }
}
