using System;
using PcShop.Core.Parts;

namespace PcShop.Core.Chassis;

/// <summary>
/// How far one screw is undone (R12): holding the left button with the screwdriver advances it,
/// letting go keeps what it got, and a full hold takes it out. Time comes in as plain seconds, so
/// the rule is testable without Godot.
/// </summary>
public sealed class ScrewState
{
    /// <summary>The project setting for how long a full hold takes, in seconds.</summary>
    public const string HoldSetting = "pc_shop/tools/hold_seconds";

    /// <summary>The shortest hold the setting may give: about a second, never a click.</summary>
    public const double MinHoldSeconds = 0.8;

    /// <summary>The longest hold the setting may give.</summary>
    public const double MaxHoldSeconds = 1.2;

    /// <summary>The hold when the setting is not changed.</summary>
    public const double DefaultHoldSeconds = 1.0;

    /// <summary>Whole turns the screw makes between fully in and fully out.</summary>
    public const double TurnsToRemove = 3;

    /// <summary>How far the screw backs out along its axis when fully undone, in metres.</summary>
    public const double WithdrawMetres = 0.015;

    private readonly double _holdSeconds;

    /// <summary>A screw that takes <paramref name="holdSeconds"/> of holding to undo.</summary>
    public ScrewState(double holdSeconds)
    {
        var parsed = ParseHold(holdSeconds);
        _holdSeconds = parsed.IsValid ? parsed.Value : throw new ArgumentOutOfRangeException(nameof(holdSeconds), parsed.Error);
    }

    /// <summary>Raised once, when the hold completes and the screw leaves the case.</summary>
    public event Action? Removed;

    /// <summary>Raised once, when a put-back hold completes and the screw is in the case again (R15).</summary>
    public event Action? Refitted;

    /// <summary>0 for a screw fully in, 1 for one fully out.</summary>
    public double Progress { get; private set; }

    /// <summary>True once the screw has been taken out.</summary>
    public bool IsOut => Progress >= 1;

    /// <summary>How far a put-back hold has got, 0 to 1. Only a screw that is out can be put back; letting go starts over.</summary>
    public double RefitProgress { get; private set; }

    /// <summary>True while a put-back hold is in progress.</summary>
    public bool IsRefitting => RefitProgress > 0;

    /// <summary>How far undone the screw looks: <see cref="Progress"/>, or the put-back winding it in from fully out.</summary>
    public double Shown => IsRefitting ? 1 - RefitProgress : Progress;

    /// <summary>The turns made so far (as shown).</summary>
    public double Turns => Shown * TurnsToRemove;

    /// <summary>The turn made so far, in radians (as shown), for a view that turns the screw about its axis.</summary>
    public double TurnRadians => Turns * Math.Tau;

    /// <summary>True while the screw is to be seen: it disappears once it is fully out (<see cref="Shown"/> reaches 1).</summary>
    public bool IsVisible => Shown < 1;

    /// <summary>True when the empty hole shows: the screw is out and the cover is on, since the screws go through the cover's lip.</summary>
    public bool HoleShown(bool coverClosed) => IsOut && coverClosed;

    /// <summary>How far the screw has backed out, in metres (as shown).</summary>
    public double Withdrawal => Shown * WithdrawMetres;

    /// <summary>Checks a configured hold length (seconds): it must lie from 0.8 s to 1.2 s.</summary>
    public static ModelDataResult<double> ParseHold(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < MinHoldSeconds || seconds > MaxHoldSeconds)
        {
            return ModelDataResult<double>.Fail(
                $"'{HoldSetting}' must be from {MinHoldSeconds} to {MaxHoldSeconds} seconds, not {seconds}");
        }

        return ModelDataResult<double>.Ok(seconds);
    }

    /// <summary>
    /// The hold to use from the project setting, <paramref name="setting"/> (null when the setting is missing): the setting
    /// when it is in range, otherwise <see cref="DefaultHoldSeconds"/>, with the reason in <c>Error</c> when it was out of range.
    /// </summary>
    public static (double Seconds, string? Error) HoldOrDefault(double? setting)
    {
        if (setting is not { } seconds)
        {
            return (DefaultHoldSeconds, null);
        }

        var parsed = ParseHold(seconds);
        return parsed.IsValid ? (parsed.Value, null) : (DefaultHoldSeconds, parsed.Error);
    }

    /// <summary>Holds for <paramref name="seconds"/> more. Does nothing once the screw is out.</summary>
    public void Hold(double seconds)
    {
        if (IsOut || seconds <= 0)
        {
            return;
        }

        Progress = Math.Min(1, Progress + (seconds / _holdSeconds));
        if (IsOut)
        {
            Removed?.Invoke();
        }
    }

    /// <summary>
    /// Puts a screw that is out back for <paramref name="seconds"/> more of holding (R15). A screw
    /// that is not out does nothing. When it completes the screw is fully in (progress 0).
    /// </summary>
    public void Refit(double seconds)
    {
        if (!IsOut || seconds <= 0)
        {
            return;
        }

        RefitProgress = Math.Min(1, RefitProgress + (seconds / _holdSeconds));
        if (RefitProgress >= 1)
        {
            RefitProgress = 0;
            Progress = 0;
            Refitted?.Invoke();
        }
    }

    /// <summary>Lets go of a put-back before it completes: the screw is out again, and the next try starts over.</summary>
    public void CancelRefit() => RefitProgress = 0;
}
