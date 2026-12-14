using System;

namespace PcShop.Core;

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
        Distance = Math.Sqrt(limits.ZoomIn * limits.ZoomOut);
    }

    /// <summary>How long an automatic zoom takes to cross the whole zoom range, in seconds (a feel setting).</summary>
    public const double EaseSeconds = 0.6;

    // Degrees in half a turn (pi radians): the conversion from the elevation in degrees to radians.
    private const double HalfTurnDegrees = 180;

    private double? _goal;
    private double? _before;

    /// <summary>The limits the view is held within.</summary>
    public ViewLimits Limits { get; private set; }

    /// <summary>How far the case has been turned about its vertical axis, in degrees (not limited).</summary>
    public double Yaw { get; private set; }

    /// <summary>Eye elevation above the bench, in degrees, within the limits.</summary>
    public double Elevation { get; private set; }

    /// <summary>Eye distance from the case, in metres, within the zoom limits.</summary>
    public double Distance { get; private set; }

    /// <summary>Turns the case by <paramref name="degrees"/>.</summary>
    public void Turn(double degrees) => Yaw += degrees;

    /// <summary>Moves the eye up (positive) or down along its arc, stopping at the limits.</summary>
    public void Tilt(double degrees) =>
        Elevation = Math.Clamp(Elevation + degrees, Limits.ElevationMin, Limits.ElevationMax);

    /// <summary>
    /// Zooms in (positive) or out (negative) by a fraction of the current distance, stopping at the limits.
    /// </summary>
    public void Zoom(double fraction)
    {
        // the player's own zoom ends any automatic one, and what to go back to
        _goal = null;
        _before = null;
        Distance = Math.Clamp(Distance * (1 - fraction), Limits.ZoomIn, Limits.ZoomOut);
    }

    /// <summary>True while the eye is easing towards a distance (<see cref="FrameWide"/> or <see cref="FrameBack"/>).</summary>
    public bool IsEasing => _goal is not null;

    /// <summary>
    /// Eases the eye out to the whole-bench zoom limit (the view that shows the cover on its trip to the background), remembering
    /// where it was. Does nothing more when it is already easing out.
    /// </summary>
    public void FrameWide()
    {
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
        if (_goal is not { } goal || seconds <= 0)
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
    public (double X, double Y, double Z) EyeOffset()
    {
        var elevation = Elevation * Math.PI / HalfTurnDegrees;
        return (0, Distance * Math.Sin(elevation), Distance * Math.Cos(elevation));
    }
}
