using System;

namespace PcShop.Core;

/// <summary>
/// How the test bench window (change 0028) holds the part: turned by hand about its vertical axis (<see cref="Yaw"/>, as far round as the player likes) and tipped
/// forward or back (<see cref="Pitch"/>, kept within <see cref="PitchLimit"/> so the part never goes over). A drag of the left button turns it; nothing else moves it.
/// </summary>
public sealed class PartTurn
{
    /// <summary>The furthest the part tips either way, in degrees (a feel setting: short of straight up, so a drag never flips it).</summary>
    public const double PitchLimit = 80;

    // Degrees in a whole turn: the yaw is kept below this.
    private const double FullTurn = 360;

    /// <summary>How far the part is turned about its vertical axis, in degrees from 0 up to (not including) 360.</summary>
    public double Yaw { get; private set; }

    /// <summary>How far the part is tipped, in degrees, within plus or minus <see cref="PitchLimit"/>; positive tips its top toward the viewer.</summary>
    public double Pitch { get; private set; }

    /// <summary>Turns the part for a drag of <paramref name="pixelsRight"/> sideways and <paramref name="pixelsDown"/> downward, at the same scale as the game's own turn.</summary>
    /// <param name="pixelsRight">Pixels the pointer moved to the right (negative: left).</param>
    /// <param name="pixelsDown">Pixels the pointer moved down (negative: up).</param>
    public void Drag(double pixelsRight, double pixelsDown)
    {
        Yaw = ((Yaw + (pixelsRight * OrbitView.DegreesPerPixelTurn)) % FullTurn + FullTurn) % FullTurn;
        Pitch = Math.Clamp(Pitch + (pixelsDown * OrbitView.DegreesPerPixelTilt), -PitchLimit, PitchLimit);
    }
}
