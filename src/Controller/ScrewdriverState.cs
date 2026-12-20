using PcShop.Core.Chassis;

namespace PcShop.Controller;

/// <summary>What a press of the left button with the screwdriver is aimed at.</summary>
public enum ScrewTarget
{
    /// <summary>Not a screw or a hole.</summary>
    None,

    /// <summary>A screw in the case.</summary>
    Screw,

    /// <summary>An empty screw hole.</summary>
    Hole,
}

/// <summary>What a press does.</summary>
public enum PressAction
{
    /// <summary>Nothing: the press is not the screwdriver's.</summary>
    Ignore,

    /// <summary>Start undoing a screw.</summary>
    Unscrew,

    /// <summary>Start putting a screw back from the tray.</summary>
    Refit,
}

/// <summary>
/// The screwdriver's hold (R12, R15, R16): which presses start an unscrew or a put-back, and when the
/// hold in progress ends. The screw it works on comes in as a <see cref="ScrewState"/>.
/// </summary>
public sealed class ScrewdriverState
{
    /// <summary>True while a hold is in progress.</summary>
    public bool IsHolding { get; private set; }

    /// <summary>True while the hold in progress is a put-back.</summary>
    public bool IsRefitting { get; private set; }

    /// <summary>
    /// What a press on <paramref name="target"/> does. A screw still in the case is unscrewed; an empty
    /// hole that is not mid-drop takes a screw from the tray when the tray has one.
    /// </summary>
    public static PressAction Classify(ScrewTarget target, bool isOut, bool isDropping, int trayCount)
    {
        if (target == ScrewTarget.Screw && !isOut)
        {
            return PressAction.Unscrew;
        }

        if (target == ScrewTarget.Hole && isOut && !isDropping && trayCount > 0)
        {
            return PressAction.Refit;
        }

        return PressAction.Ignore;
    }

    /// <summary>Starts a hold, a put-back when <paramref name="refit"/> is true.</summary>
    public void Begin(bool refit)
    {
        IsHolding = true;
        IsRefitting = refit;
    }

    /// <summary>Lets go: a put-back in progress is cancelled on <paramref name="screw"/>. Returns true when it was.</summary>
    public bool Release(ScrewState screw)
    {
        System.ArgumentNullException.ThrowIfNull(screw);
        var cancelled = IsHolding && IsRefitting;
        if (cancelled)
        {
            screw.CancelRefit();
        }

        End();
        return cancelled;
    }

    /// <summary>Holds <paramref name="screw"/> for <paramref name="seconds"/> more. Returns true when the hold has ended (the screw is out, or the put-back is done).</summary>
    public bool Advance(ScrewState screw, double seconds)
    {
        System.ArgumentNullException.ThrowIfNull(screw);
        if (!IsHolding)
        {
            return false;
        }

        if (IsRefitting)
        {
            screw.Refit(seconds);
        }
        else
        {
            screw.Hold(seconds);
        }

        var ended = IsRefitting ? !screw.IsRefitting : screw.IsOut;
        if (ended)
        {
            End();
        }

        return ended;
    }

    private void End()
    {
        IsHolding = false;
        IsRefitting = false;
    }
}
