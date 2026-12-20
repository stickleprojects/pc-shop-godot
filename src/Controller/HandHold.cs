using System;
using Godot;

namespace PcShop.Controller;

/// <summary>How near the held part's camera may come, in metres from the middle of the part.</summary>
/// <param name="Nearest">The nearest: just short of the part reaching the eye.</param>
/// <param name="Start">Where the part starts: where the whole part fits the picture at any turn, for a part of any size.</param>
/// <param name="Furthest">The furthest: a set multiple beyond the start, so the player can zoom out from where the part comes up.</param>
public sealed record HandLimits(double Nearest, double Start, double Furthest);

/// <summary>Where a held part goes back to when it is put down (R5).</summary>
/// <param name="Place">The place it was picked up from.</param>
/// <param name="Origin">Its transform there, as recorded when it was picked up.</param>
public sealed record HandBack(PartPlace Place, Transform3D Origin);

/// <summary>
/// The part being held for a close look (0018): how it is turned (R2), how near it is (R3) and where it came from (R5).
/// It knows nothing of what the part is. A part's size and the camera's field of view set its limits, so any part fits.
/// </summary>
public sealed class HandHold
{
    /// <summary>Degrees the part turns for each pixel of drag (a feel setting, the same as the case's turn).</summary>
    public const double DegreesPerPixel = OrbitView.DegreesPerPixelTurn;

    /// <summary>Degrees a second that <c>Q</c> or <c>E</c> is held down rolls the part (a feel setting).</summary>
    public const double RollDegreesPerSecond = FullTurnDegrees / FullRollSeconds;

    // How long Q or E is held down to roll the part all the way round (a feel setting).
    private const double FullRollSeconds = 3;

    private readonly Vector3 _startTurnDegrees;

    // How much further than the start the furthest is, as a multiple of the start distance (a feel setting): the part then covers
    // a little under half the area it does at the start, and still more than the card does in the bench's start view. The start
    // distance is set in one place, HandLimits.Start, which LimitsFor works out.
    private const double FurthestMultiple = 1.5;

    // How far from the middle of the part the nearest camera is, as a multiple of the ball round the part:
    // a little outside it, so the part never reaches the eye whatever its turn.
    private const double NearestMargin = 1.15;

    // The middle of a range: half a size is from the middle to a side, and half a field of view is from the view's axis to its edge.
    private const double Half = 0.5;

    // The field of view must lie strictly between nothing and a straight line (degrees).
    private const double StraightAngle = 180;

    private const double FullTurnDegrees = 2 * StraightAngle;

    private bool _isHeld = true;

    /// <summary>Picks a part up from <paramref name="place"/> where it has <paramref name="origin"/>; it is <paramref name="size"/> big, and <paramref name="fovDegrees"/> is the camera's field of view.</summary>
    /// <param name="place">Where the part is.</param>
    /// <param name="origin">Its transform there.</param>
    /// <param name="size">The size of its box, in metres.</param>
    /// <param name="fovDegrees">The vertical field of view of the camera that looks at it.</param>
    /// <param name="startTurnDegrees">How it is turned when it comes up (its <c>hand.view</c>), as Euler angles in degrees.</param>
    public HandHold(PartPlace place, Transform3D origin, Vector3 size, double fovDegrees, Vector3 startTurnDegrees)
    {
        Place = place;
        Origin = origin;
        Limits = LimitsFor(size, fovDegrees);
        _startTurnDegrees = startTurnDegrees;
        Orientation = TurnedBy(startTurnDegrees);
        Distance = Limits.Start;
    }

    /// <summary>Where the part was picked up from.</summary>
    public PartPlace Place { get; }

    /// <summary>Its transform there.</summary>
    public Transform3D Origin { get; }

    /// <summary>How near the camera may come.</summary>
    public HandLimits Limits { get; }

    /// <summary>How the part is turned now.</summary>
    public Basis Orientation { get; private set; }

    /// <summary>The camera's distance from the middle of the part, in metres, within the limits.</summary>
    public double Distance { get; private set; }

    /// <summary>True until the part is put down.</summary>
    public bool IsHeld => _isHeld;

    /// <summary>
    /// The limits for a part of <paramref name="size"/> seen by a camera with <paramref name="fovDegrees"/>: it fits the picture
    /// at the start, whatever its turn, since a ball round it fits; the furthest is a set multiple beyond that; and the nearest stops
    /// short of the part reaching the eye.
    /// </summary>
    public static HandLimits LimitsFor(Vector3 size, double fovDegrees)
    {
        if (fovDegrees <= 0 || fovDegrees >= StraightAngle)
        {
            throw new ArgumentOutOfRangeException(nameof(fovDegrees), fovDegrees, "the field of view must be between 0 and 180 degrees");
        }

        var radius = size.Length() * Half;
        if (!(radius > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "a part to hold must have a size");
        }

        var fits = radius / Math.Sin(fovDegrees * Math.PI / StraightAngle * Half);
        var start = Math.Max(fits, radius * NearestMargin);
        return new HandLimits(radius * NearestMargin, start, start * FurthestMultiple);
    }

    /// <summary>
    /// Turns the part for a pointer drag of <paramref name="relative"/> pixels: about the screen's own axes, so a drag to the left
    /// always turns the part to the left whatever its turn, and a drag down brings its front down. Nothing limits any axis.
    /// </summary>
    public void Turn(Vector2 relative)
    {
        Require();
        var sideways = new Basis(Vector3.Up, Mathf.DegToRad((float)(relative.X * DegreesPerPixel)));
        var upDown = new Basis(Vector3.Right, Mathf.DegToRad((float)(relative.Y * DegreesPerPixel)));
        Orientation = (upDown * sideways * Orientation).Orthonormalized();
    }

    /// <summary>Rolls the part counterclockwise, as seen, for <paramref name="seconds"/> (<c>Q</c> held down).</summary>
    public void RollCounterclockwise(double seconds) => Roll(seconds);

    /// <summary>Rolls the part clockwise, as seen, for <paramref name="seconds"/> (<c>E</c> held down).</summary>
    public void RollClockwise(double seconds) => Roll(-seconds);

    /// <summary>
    /// Follows a right-drag of <paramref name="relative"/> pixels: to the right rolls the part clockwise, as seen, and to the left counterclockwise,
    /// and up and down bring it nearer and further (<see cref="ZoomDrag"/>).
    /// </summary>
    public void RightDrag(Vector2 relative)
    {
        RollBy(-relative.X * DegreesPerPixel);
        ZoomDrag(relative);
    }

    /// <summary>Brings the part back to how it came up: its first turn and its first distance.</summary>
    public void Reset()
    {
        Require();
        Orientation = TurnedBy(_startTurnDegrees);
        Distance = Limits.Start;
    }

    /// <summary>Brings the part nearer (positive) or further (negative) by a fraction of the distance, stopping at the limits.</summary>
    public void Zoom(double fraction)
    {
        Require();
        Distance = Math.Clamp(Distance * (1 - fraction), Limits.Nearest, Limits.Furthest);
    }

    /// <summary>Zooms one step (a wheel notch or a key) nearer, or further when <paramref name="nearer"/> is false.</summary>
    public void ZoomStep(bool nearer) => Zoom(nearer ? OrbitView.ZoomPerStep : -OrbitView.ZoomPerStep);

    /// <summary>Zooms for a right-drag of <paramref name="relative"/> pixels: up brings the part nearer, as the wheel does.</summary>
    public void ZoomDrag(Vector2 relative) => Zoom(-relative.Y * OrbitView.ZoomPerPixel);

    /// <summary>Puts the part down: gives back where it came from, exactly as recorded, and ends the hold.</summary>
    public HandBack PutDown()
    {
        Require();
        _isHeld = false;
        return new HandBack(Place, Origin);
    }

    // A basis turned by Euler angles in degrees, in the order Godot turns a node (Z first, then X, then Y). Written out because
    // Basis.FromEuler brings in a Godot type (EulerOrder) that the core may not use (ADR 0001, Amendment 1).
    private static Basis TurnedBy(Vector3 degrees) =>
        new Basis(Vector3.Up, Mathf.DegToRad(degrees.Y)) * new Basis(Vector3.Right, Mathf.DegToRad(degrees.X)) * new Basis(Vector3.Back, Mathf.DegToRad(degrees.Z));

    private void Roll(double seconds) => RollBy(seconds * RollDegreesPerSecond);

    // Counterclockwise, as seen, for positive degrees.
    private void RollBy(double degrees)
    {
        Require();
        var roll = new Basis(Vector3.Back, Mathf.DegToRad((float)degrees));
        Orientation = (roll * Orientation).Orthonormalized();
    }

    private void Require()
    {
        if (!_isHeld)
        {
            throw new InvalidOperationException("the part has been put down");
        }
    }
}
