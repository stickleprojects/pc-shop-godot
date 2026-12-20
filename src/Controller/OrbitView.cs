using System;
using Godot;
using PcShop.Core.Parts;

namespace PcShop.Controller;

/// <summary>
/// The bench camera as a turntable: the case turns about its vertical axis (<see cref="Yaw"/>) while
/// the eye moves on an arc round it (<see cref="Elevation"/>) at a distance (<see cref="Distance"/>).
/// Every limit comes from the case model's data (<see cref="ViewLimits"/>), never from code.
/// </summary>
public sealed class OrbitView
{
    /// <summary>Starts at the model's start elevation, turned square on, midway between the zoom limits.</summary>
    public OrbitView(ViewLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        Limits = limits;
        Elevation = limits.ElevationStart;
        Distance = StartDistance;
    }

    /// <summary>How long an automatic zoom takes to cross the whole zoom range, in seconds (a feel setting).</summary>
    public const double EaseSeconds = 0.6;

    /// <summary>How long the move in from the zoomed-out start takes, in seconds (a feel setting).</summary>
    public const double MoveInSeconds = 1.0;

    /// <summary>Degrees the case turns for each pixel of a sideways drag (a feel setting, not a model limit).</summary>
    public const double DegreesPerPixelTurn = 0.4;

    /// <summary>Degrees the eye moves on its arc for each pixel of an up or down drag (a feel setting).</summary>
    public const double DegreesPerPixelTilt = 0.3;

    /// <summary>The fraction of the distance a pixel of right-drag zooms (a feel setting).</summary>
    public const double ZoomPerPixel = 0.004;

    /// <summary>The fraction of the distance a wheel notch or a +/- key zooms (a feel setting).</summary>
    public const double ZoomPerStep = 0.1;

    // Degrees in half a turn (pi radians): the conversion from the elevation in degrees to radians.
    private const double HalfTurnDegrees = 180;

    // Degrees in a whole turn: a turn of this many leaves the case facing as before.
    private const double FullTurnDegrees = 360;

    // The smoothstep curve 3t^2 - 2t^3: a smooth start and end for the move in.
    private const double SmoothstepThree = 3;
    private const double SmoothstepTwo = 2;

    private double? _goal;
    private double? _before;

    // The move in: the seconds gone, and where it set out from (the turn as the way still to go, the shorter way round).
    private double? _moveElapsed;
    private double _moveFromDistance;
    private double _moveFromElevation;
    private double _moveFromYaw;
    private double _moveYawToGo;

    // The cover's trip has taken the distance over from the move, which only finishes the tilt and turn.
    private bool _coverHasDistance;

    /// <summary>True while the left button is held: a drag turns the case and moves the eye on its arc.</summary>
    public bool Turning { get; set; }

    /// <summary>True while the right button is held: a drag up or down zooms.</summary>
    public bool Zooming { get; set; }

    /// <summary>True while a button that moves the view is held.</summary>
    public bool Dragging => Turning || Zooming;

    /// <summary>The limits the view is held within.</summary>
    public ViewLimits Limits { get; private set; }

    /// <summary>How far the case has been turned about its vertical axis, in degrees (not limited).</summary>
    public double Yaw { get; private set; }

    /// <summary>Eye elevation above the bench, in degrees, within the limits.</summary>
    public double Elevation { get; private set; }

    /// <summary>Eye distance from the case, in metres, within the zoom limits.</summary>
    public double Distance { get; private set; }

    /// <summary>The distance of the start view: midway between the zoom limits.</summary>
    private double StartDistance => Math.Sqrt(Limits.ZoomIn * Limits.ZoomOut);

    /// <summary>True while the view is moving in from the zoomed-out start (<see cref="MoveIn"/>).</summary>
    public bool IsMoving => _moveElapsed is not null && !_coverHasDistance;

    /// <summary>Turns the case by <paramref name="degrees"/>. The player's own turn ends the move in.</summary>
    public void Turn(double degrees)
    {
        _moveElapsed = null;
        Yaw += degrees;
    }

    /// <summary>Moves the eye up (positive) or down along its arc, stopping at the limits. It ends the move in.</summary>
    public void Tilt(double degrees)
    {
        _moveElapsed = null;
        Elevation = Math.Clamp(Elevation + degrees, Limits.ElevationMin, Limits.ElevationMax);
    }

    /// <summary>Puts the eye at the furthest zoom, where the whole bench shows, ending any move or ease in progress.</summary>
    public void StartWide()
    {
        _moveElapsed = null;
        _goal = null;
        _before = null;
        Distance = Limits.ZoomOut;
    }

    /// <summary>
    /// Starts the move in: distance, tilt and turn (the shorter way round) ease to the start view over
    /// <see cref="MoveInSeconds"/>, from wherever the player has left them.
    /// </summary>
    public void MoveIn()
    {
        _goal = null;
        _before = null;
        _moveElapsed = 0;
        _coverHasDistance = false;
        _moveFromDistance = Distance;
        _moveFromElevation = Elevation;
        _moveFromYaw = Yaw;
        _moveYawToGo = -Math.IEEERemainder(Yaw, FullTurnDegrees);
    }

    /// <summary>
    /// Zooms in (positive) or out (negative) by a fraction of the current distance, stopping at the limits.
    /// </summary>
    public void Zoom(double fraction)
    {
        // the player's own zoom ends any automatic one, and what to go back to
        _moveElapsed = null;
        _goal = null;
        _before = null;
        Distance = Math.Clamp(Distance * (1 - fraction), Limits.ZoomIn, Limits.ZoomOut);
    }

    /// <summary>Zooms one step (a wheel notch or a key) in, or out when <paramref name="zoomIn"/> is false.</summary>
    public void ZoomStep(bool zoomIn) => Zoom(zoomIn ? ZoomPerStep : -ZoomPerStep);

    /// <summary>
    /// Moves the view for a pointer motion of <paramref name="relative"/> pixels with a button held: the left button turns
    /// the case (sideways) and tilts the eye (dragging down brings the top of the case towards you, so the eye rises); the
    /// right button zooms in on a drag up, as the wheel does. Returns true when the view was moved, false with no button held.
    /// </summary>
    public bool Drag(Vector2 relative)
    {
        if (Turning)
        {
            Turn(relative.X * DegreesPerPixelTurn);
            Tilt(relative.Y * DegreesPerPixelTilt);
            return true;
        }

        if (Zooming)
        {
            Zoom(-relative.Y * ZoomPerPixel);
            return true;
        }

        return false;
    }

    /// <summary>True while the eye is easing towards a distance (<see cref="FrameWide"/> or <see cref="FrameBack"/>).</summary>
    public bool IsEasing => _goal is not null;

    /// <summary>
    /// Eases the eye out to the whole-bench zoom limit (the view that shows the cover on its trip to the background), remembering
    /// where it was. Does nothing more when it is already easing out.
    /// </summary>
    public void FrameWide()
    {
        if (IsMoving)
        {
            // the cover's trip takes the distance over from the move in, which still brings the tilt and turn to the start view
            _coverHasDistance = true;
            _before = StartDistance;
        }

        _before ??= Distance;
        _goal = Limits.ZoomOut;
    }

    /// <summary>
    /// Eases the eye back to where it was before <see cref="FrameWide"/>, unless the player has zoomed since
    /// (then their zoom stands).
    /// </summary>
    public void FrameBack()
    {
        if (_before is { } before)
        {
            _goal = Math.Clamp(before, Limits.ZoomIn, Limits.ZoomOut);
            _before = null;
        }
        else
        {
            _goal = null;
        }
    }

    /// <summary>Lets <paramref name="seconds"/> pass for an easing zoom: it crosses the whole zoom range in <see cref="EaseSeconds"/>.</summary>
    public void Advance(double seconds)
    {
        if (seconds <= 0)
        {
            return;
        }

        if (_moveElapsed is { } elapsed)
        {
            AdvanceMove(elapsed + seconds);
            if (!_coverHasDistance)
            {
                return;
            }
        }

        if (_goal is not { } goal)
        {
            return;
        }

        var step = (Limits.ZoomOut - Limits.ZoomIn) / EaseSeconds * seconds;
        Distance = Distance < goal ? Math.Min(goal, Distance + step) : Math.Max(goal, Distance - step);
        if (Distance == goal)
        {
            _goal = null;
        }
    }

    private void AdvanceMove(double elapsed)
    {
        var done = elapsed >= MoveInSeconds;
        var t = Math.Min(elapsed / MoveInSeconds, 1);
        var eased = t * t * (SmoothstepThree - (SmoothstepTwo * t));
        if (!_coverHasDistance)
        {
            Distance = Math.Clamp(_moveFromDistance + ((StartDistance - _moveFromDistance) * eased), Limits.ZoomIn, Limits.ZoomOut);
        }

        Elevation = Math.Clamp(
            _moveFromElevation + ((Limits.ElevationStart - _moveFromElevation) * eased),
            Limits.ElevationMin,
            Limits.ElevationMax);
        Yaw = _moveFromYaw + (_moveYawToGo * eased);
        if (done)
        {
            // a whole number of turns from the start view looks the same: land on it exactly
            Yaw = 0;
            _moveElapsed = null;
        }
        else
        {
            _moveElapsed = elapsed;
        }
    }

    /// <summary>Takes new limits (the model data changed) and pulls the elevation and distance inside them.</summary>
    public void SetLimits(ViewLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        Limits = limits;
        Elevation = Math.Clamp(Elevation, limits.ElevationMin, limits.ElevationMax);
        Distance = Math.Clamp(Distance, limits.ZoomIn, limits.ZoomOut);
        _goal = _goal is { } goal ? Math.Clamp(goal, limits.ZoomIn, limits.ZoomOut) : null;
        _before = _before is { } before ? Math.Clamp(before, limits.ZoomIn, limits.ZoomOut) : null;
    }

    /// <summary>
    /// Where the eye is relative to the point it looks at: in front of the case (+Z) and above the
    /// bench (+Y), <see cref="Distance"/> away. The case turns, so the eye never goes round it.
    /// </summary>
    public Vector3 EyeOffset()
    {
        var elevation = Elevation * Math.PI / HalfTurnDegrees;
        return new Vector3(0, (float)(Distance * Math.Sin(elevation)), (float)(Distance * Math.Cos(elevation)));
    }
}
