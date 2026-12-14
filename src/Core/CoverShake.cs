using System;
using Godot;

namespace PcShop.Core;

/// <summary>
/// The shake of a locked cover (R14): a short, fading wobble along the cover's x axis, started by a drag
/// the screws do not allow. Time only: the game layer calls <see cref="Advance"/> every frame and adds
/// <see cref="Offset"/> to the cover's place.
/// </summary>
public sealed class CoverShake
{
    /// <summary>How long one shake lasts, in seconds (a feel setting).</summary>
    public const double Seconds = 0.25;

    /// <summary>How many wobbles a second the shake makes (a feel setting).</summary>
    public const double Hertz = 28;

    /// <summary>How far the cover moves at the start of the shake, in metres (a feel setting).</summary>
    public const float Metres = 0.004f;

    // The shake starts over, so a new one has not begun: its age is already past the end.
    private double _age = Seconds;

    /// <summary>True while the cover is shaking.</summary>
    public bool IsShaking => _age < Seconds;

    /// <summary>Starts a shake from the beginning.</summary>
    public void Start() => _age = 0;

    /// <summary>Lets <paramref name="seconds"/> pass. Does nothing when no shake is running.</summary>
    public void Advance(double seconds)
    {
        if (IsShaking)
        {
            _age += seconds;
        }
    }

    /// <summary>How far the cover is moved by the shake now: zero when it is not shaking, else along x, fading to zero by the end.</summary>
    public Vector3 Offset
    {
        get
        {
            if (!IsShaking)
            {
                return Vector3.Zero;
            }

            var fade = 1 - (_age / Seconds);
            return new Vector3((float)(Math.Sin(_age * Hertz * Math.Tau) * fade) * Metres, 0, 0);
        }
    }
}
