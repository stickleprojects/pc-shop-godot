using System;

namespace PcShop.Core;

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

    /// <summary>0 for a screw fully in, 1 for one fully out.</summary>
    public double Progress { get; private set; }

    /// <summary>True once the screw has been taken out.</summary>
    public bool IsOut => Progress >= 1;

    /// <summary>The turns made so far.</summary>
    public double Turns => Progress * TurnsToRemove;

    /// <summary>How far the screw has backed out, in metres.</summary>
    public double Withdrawal => Progress * WithdrawMetres;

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
}
