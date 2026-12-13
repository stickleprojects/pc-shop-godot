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
    public void Zoom(double fraction) =>
        Distance = Math.Clamp(Distance * (1 - fraction), Limits.ZoomIn, Limits.ZoomOut);

    /// <summary>Takes new limits (the model data changed) and pulls the elevation and distance inside them.</summary>
    public void SetLimits(ViewLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        Limits = limits;
        Elevation = Math.Clamp(Elevation, limits.ElevationMin, limits.ElevationMax);
        Distance = Math.Clamp(Distance, limits.ZoomIn, limits.ZoomOut);
    }

    /// <summary>
    /// Where the eye is relative to the point it looks at: in front of the case (+Z) and above the
    /// bench (+Y), <see cref="Distance"/> away. The case turns, so the eye never goes round it.
    /// </summary>
    public (double X, double Y, double Z) EyeOffset()
    {
        var elevation = Elevation * Math.PI / 180;
        return (0, Distance * Math.Sin(elevation), Distance * Math.Cos(elevation));
    }
}
