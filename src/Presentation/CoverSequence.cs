using System;

namespace PcShop.Presentation;

/// <summary>The stage a cover trip is in.</summary>
public enum CoverLeg
{
    /// <summary>No trip is running.</summary>
    Idle,

    /// <summary>The eye is easing out so the cover's trip can be seen.</summary>
    EasingOut,

    /// <summary>The cover is moving between the case and the background.</summary>
    Travelling,

    /// <summary>The eye is easing back to where the player had it.</summary>
    EasingIn,
}

/// <summary>
/// The cover's trip between the case and its resting place in the background (decided by Kieron on 14 Dec):
/// the eye eases out, the cover travels, the eye eases back in. The same three legs run both ways. While the
/// cover is <see cref="Detached"/> it is not on the turntable, so turning the case leaves it where it is.
/// Time only, no Godot: the game layer moves the eye and the cover, and tells this class when the eye has stopped easing.
/// </summary>
public sealed class CoverSequence
{
    // The smoothstep curve 3t^2 - 2t^3, written t * t * (3 - 2t): its flat start and end make the cover's travel slow at both ends.
    // These are the coefficients of its square and cube terms.
    private const double SmoothstepSquareTerm = 3;
    private const double SmoothstepCubeTerm = 2;

    /// <summary>How long the cover takes to travel, in seconds (a feel setting).</summary>
    public const double TravelSeconds = 0.6;

    /// <summary>How high the cover is lifted at the middle of its trip, in metres, so it clears the bench and the case (a feel setting).</summary>
    public const double LiftMetres = 0.12;

    private double _elapsed;

    /// <summary>Raised after the leg changes (including back to <see cref="CoverLeg.Idle"/>).</summary>
    public event Action<CoverLeg>? LegChanged;

    /// <summary>The leg of the trip now.</summary>
    public CoverLeg Leg { get; private set; }

    /// <summary>True when the trip now (or the last one) goes to the background, false when it goes back to the case.</summary>
    public bool ToBackground { get; private set; }

    /// <summary>True while the cover is off the turntable: from the moment it leaves the case until it is back beside it.</summary>
    public bool Detached { get; private set; }

    /// <summary>True while a trip is running.</summary>
    public bool Running => Leg != CoverLeg.Idle;

    /// <summary>True when the cover rests in the background and can be fetched (no trip is running).</summary>
    public bool CanFetch => Detached && !Running;

    /// <summary>How far along its travel the cover is, 0 to 1, eased (slow at both ends). 0 before the travel and 1 after it.</summary>
    public double Along
    {
        get
        {
            var t = Math.Clamp(_elapsed / TravelSeconds, 0, 1);
            return t * t * (SmoothstepSquareTerm - (SmoothstepCubeTerm * t));
        }
    }

    /// <summary>How far the cover is lifted, in metres, <paramref name="along"/> (0 to 1) of the way on its trip: up and over, zero at both ends and <see cref="LiftMetres"/> in the middle.</summary>
    public static double Lift(double along) => Math.Sin(along * Math.PI) * LiftMetres;

    /// <summary>Starts a trip to the background. Does nothing while a trip is running or when the cover is already there.</summary>
    public bool SendToBackground() => Start(toBackground: true);

    /// <summary>Starts a trip back beside the case. Does nothing while a trip is running or when the cover is not in the background.</summary>
    public bool FetchBack() => Start(toBackground: false);

    private bool Start(bool toBackground)
    {
        if (Running || Detached == toBackground)
        {
            return false;
        }

        ToBackground = toBackground;
        _elapsed = 0;
        Enter(CoverLeg.EasingOut);
        return true;
    }

    /// <summary>
    /// Lets <paramref name="seconds"/> pass. <paramref name="eyeEasing"/> is true while the eye is still easing:
    /// a leg that waits for the eye ends the moment it stops (the player's own zoom stops it too).
    /// </summary>
    public void Advance(double seconds, bool eyeEasing)
    {
        switch (Leg)
        {
            case CoverLeg.EasingOut when !eyeEasing:
                if (ToBackground)
                {
                    Detached = true;
                }

                Enter(CoverLeg.Travelling);
                break;
            case CoverLeg.Travelling when seconds > 0:
                _elapsed += seconds;
                if (_elapsed >= TravelSeconds)
                {
                    _elapsed = TravelSeconds;
                    if (!ToBackground)
                    {
                        Detached = false;
                    }

                    Enter(CoverLeg.EasingIn);
                }

                break;
            case CoverLeg.EasingIn when !eyeEasing:
                Enter(CoverLeg.Idle);
                break;
        }
    }

    private void Enter(CoverLeg leg)
    {
        Leg = leg;
        LegChanged?.Invoke(leg);
    }
}
