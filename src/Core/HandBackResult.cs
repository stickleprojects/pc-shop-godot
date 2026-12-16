namespace PcShop.Core;

/// <summary>How a hand back ended.</summary>
public enum HandBackOutcome
{
    /// <summary>Every criterion was met: the job paid and the ticket closed.</summary>
    Paid,

    /// <summary>The job is not open, so nothing was checked.</summary>
    NoOpenJob,

    /// <summary>A criterion was not met: nothing was paid and the ticket stays open.</summary>
    NotDone,
}

/// <summary>What a press of Hand back came to.</summary>
/// <param name="Outcome">How it ended.</param>
/// <param name="FirstUnmet">For <see cref="HandBackOutcome.NotDone"/>, the first criterion in the job's list order that was not met; otherwise null.</param>
public sealed record HandBackResult(HandBackOutcome Outcome, SuccessCriterion? FirstUnmet = null)
{
    /// <summary>Paid and closed.</summary>
    public static HandBackResult Paid { get; } = new(HandBackOutcome.Paid);

    /// <summary>No open job.</summary>
    public static HandBackResult NoOpenJob { get; } = new(HandBackOutcome.NoOpenJob);

    /// <summary>Refused for <paramref name="unmet"/>, the first criterion not met.</summary>
    public static HandBackResult NotDone(SuccessCriterion unmet) => new(HandBackOutcome.NotDone, unmet);
}
