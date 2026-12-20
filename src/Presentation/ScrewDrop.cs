using System;

namespace PcShop.Presentation;

/// <summary>
/// A screw that has just come out falling into the tray (R12): a short flight from its hole to the tray
/// that speeds up as it goes, like a drop. The tray's count goes up when it lands, not before. Time comes
/// in as plain seconds, so the rule is testable without Godot.
/// </summary>
public sealed class ScrewDrop
{
    /// <summary>How long the flight takes, in seconds (a feel setting: short enough not to hold anything up).</summary>
    public const double DefaultSeconds = 0.4;

    private readonly double _seconds;

    /// <summary>A drop that takes <paramref name="seconds"/> from start to landing.</summary>
    public ScrewDrop(double seconds = DefaultSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(seconds, 0);
        _seconds = seconds;
    }

    /// <summary>Raised once, as the screw lands.</summary>
    public event Action? Landed;

    /// <summary>True from <see cref="Start"/> until the screw lands.</summary>
    public bool IsFalling { get; private set; }

    /// <summary>How much of the flight's time has gone, 0 to 1.</summary>
    public double Elapsed { get; private set; }

    /// <summary>How far along the path the screw is, 0 (at its hole) to 1 (in the tray): it starts slowly and speeds up.</summary>
    public double Along => Elapsed * Elapsed;

    /// <summary>
    /// Begins the flight; does nothing when one is already under way. With nowhere to fly to
    /// (<paramref name="hasTarget"/> false) the screw lands at once: <see cref="Landed"/> is raised and it never falls.
    /// </summary>
    public void Start(bool hasTarget = true)
    {
        if (IsFalling)
        {
            return;
        }

        if (!hasTarget)
        {
            Landed?.Invoke();
            return;
        }

        IsFalling = true;
        Elapsed = 0;
    }

    /// <summary>Lets <paramref name="seconds"/> pass. Raises <see cref="Landed"/> once, when the flight ends.</summary>
    public void Advance(double seconds)
    {
        if (!IsFalling || seconds <= 0)
        {
            return;
        }

        Elapsed = Math.Min(1, Elapsed + (seconds / _seconds));
        if (Elapsed >= 1)
        {
            IsFalling = false;
            Landed?.Invoke();
        }
    }
}
