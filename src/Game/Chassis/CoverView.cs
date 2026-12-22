using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Game.Audio;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Presentation;
using PcShop.Domain.Chassis;

namespace PcShop.Game.Chassis;

/// <summary>
/// The cover on the case (R13 to R15): drag it along its rails and it follows the pointer; with a screw
/// in it will not move but shakes and clicks; dragged past the end of its rails it goes to the background:
/// the eye eases out, the cover travels off the turntable to its resting place (the bench's named point
/// <c>place.cover_background</c>), and the eye eases back (Kieron, playtest 14 Dec). There it is off the turntable,
/// so turning the case leaves it still; clicking it brings it back beside the case the same way, ready to be
/// dragged onto the rails. A press on the cover does not reach the camera, so it does not turn the view (the
/// rest of the bench and case still do).
/// </summary>
public partial class CoverView : Node
{
    // The way the cover slides off, in the case's own frame (the screws back out the same way).
    private static readonly Vector3 Outward = new(0, 0, -1);

    private PartPicker? _picker;
    private CameraRig? _camera;
    private Hud? _hud;
    private Node3D? _case;
    private Node3D? _cover;
    private Node3D? _stage;
    private Node3D? _background;
    private Transform3D _rest;
    private bool _dragging;
    private readonly CoverShake _shake = new();
    private SoundPlayer? _sound;

    private Core.Chassis.Chassis? _chassis;

    /// <summary>Where the cover is on its rails (and whether it is off them): the chassis's cover.</summary>
    public CoverState State => _chassis!.Cover;

    /// <summary>The trip to and from the background.</summary>
    public CoverSequence Trip { get; } = new();

    /// <summary>The cover's model root.</summary>
    public Node3D Cover => _cover!;

    /// <summary>True while the cover is shaking (a locked drag).</summary>
    public bool IsShaking => _shake.IsShaking;

    /// <summary>How many times the cover has started to shake.</summary>
    public int ShakeCount { get; private set; }

    /// <summary>How many times the click has been asked for (it is played, logged and captioned by the <see cref="SoundPlayer"/>).</summary>
    public int ClickCount { get; private set; }

    /// <summary>True while the player holds the left button on the cover.</summary>
    public bool Dragging => _dragging;

    /// <summary>Gives the cover what it works with (the main scene does this when it is ready).</summary>
    /// <param name="background">The bench's named point where the cover's origin goes, and how it is turned, when it rests in the background.</param>
    /// <param name="stage">The fixed node the cover is put under while it is off the turntable.</param>
    public void Setup(Node3D caseBody, Node3D cover, Core.Chassis.Chassis chassis, Node3D background, Node3D stage, PartPicker picker, CameraRig camera, Hud hud, SoundPlayer sound)
    {
        _case = caseBody;
        _cover = cover;
        _rest = cover.Transform;
        _background = background;
        _stage = stage;
        _chassis = chassis;
        State.Changed += Place;
        Trip.LegChanged += OnLeg;
        _picker = picker;
        _camera = camera;
        _hud = hud;
        _sound = sound;
    }

    // The eye eases out to the whole-bench zoom while the cover is off on its trip, and back to where it was after (the player's own zoom ends either).
    private void OnLeg(CoverLeg leg)
    {
        switch (leg)
        {
            case CoverLeg.EasingOut:
                _camera?.View?.FrameWide();
                break;
            case CoverLeg.Travelling when Trip.ToBackground:
                _cover!.Reparent(_stage!, keepGlobalTransform: true);
                break;
            case CoverLeg.EasingIn:
                if (!Trip.ToBackground)
                {
                    _cover!.Reparent(_case!, keepGlobalTransform: true);
                    Place();
                }

                _camera?.View?.FrameBack();
                break;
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
        if (part is null || Things.KindOf(part) != ThingKind.Cover)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        var tool = _hud!.Toolbar.State.Selected;
        if (!ToolUse.Acts(tool, ThingKind.Cover))
        {
            if (CoverGuard.GuardPress(tool) is { } refusal)
            {
                _hud.Message.ShowRefusal(refusal);
            }

            return;
        }

        if (Trip.CanFetch)
        {
            // a click on the cover in the background brings it back beside the case
            Trip.FetchBack();
        }
        else if (!Trip.Running)
        {
            _dragging = true;
        }
    }

    private void OnMotion(InputEventMouseMotion motion)
    {
        var outcome = _chassis!.DragCover(AlongRails(motion.Relative));
        if (outcome == CoverDragOutcome.SetAside)
        {
            _dragging = false;
            Trip.SendToBackground();
        }

        if (outcome == CoverDragOutcome.Locked && !IsShaking)
        {
            _shake.Start();
            ShakeCount++;
            ClickCount++;
            _sound!.PlayClick();
        }
    }

    // The drag in metres along the rails (positive is off the case): the motion projected on the rails as the eye sees them.
    private double AlongRails(Vector2 relative)
    {
        var rails = _case!.GlobalBasis * Outward;
        var from = _case.ToGlobal(Outward * (float)State.Position);
        var a = _camera!.UnprojectPosition(from);
        var b = _camera.UnprojectPosition(from + (rails * RailProjection.RulerMetres));
        return RailProjection.MetresAlong(relative, a, b);
    }

    public override void _Process(double delta)
    {
        if (_cover is null)
        {
            return;
        }

        _shake.Advance(delta);
        if (Trip.Running)
        {
            Trip.Advance(delta, _camera?.View is { IsEasing: true });
        }

        Place();
    }

    // The cover's resting place in the background, in the world.
    private Transform3D BackgroundTransform() =>
        new(_background!.GlobalBasis.Orthonormalized() * _rest.Basis, _background.GlobalPosition);

    // Where the cover is when it has slid right off its rails, beside the case, at the case's yaw now.
    private Transform3D SlideOffTransform() =>
        _case!.GlobalTransform * new Transform3D(_rest.Basis, _rest.Origin + (Outward * (float)State.Travel));

    // Puts the cover where the state says, with the shake on top; off the turntable, where the trip says.
    private void Place()
    {
        if (_cover is null)
        {
            return;
        }

        if (Trip.Detached)
        {
            PlaceOffTheTurntable();
            return;
        }

        _cover.Transform = new Transform3D(_rest.Basis, _rest.Origin + OnRails + _shake.Offset);
    }

    private void PlaceOffTheTurntable()
    {
        if (Trip.Leg != CoverLeg.Travelling)
        {
            _cover!.GlobalTransform = BackgroundTransform();
            return;
        }

        var at = TripPose(Trip.ToBackground, (float)Trip.Along);
        _cover!.GlobalTransform = at;
    }

    /// <summary>Where the cover is, in the world, <paramref name="along"/> (0 to 1) of the way on its trip, lifted on the way: to the background from its slide-off place at the case's yaw now, or back.</summary>
    public Transform3D TripPose(bool toBackground, float along)
    {
        var (from, to) = toBackground ? (SlideOffTransform(), BackgroundTransform()) : (BackgroundTransform(), SlideOffTransform());
        var at = from.InterpolateWith(to, along);
        // up and over: the cover is lifted on its way so it does not drag through the bench or the case
        at.Origin += Vector3.Up * (float)CoverSequence.Lift(along);
        return at;
    }
}
