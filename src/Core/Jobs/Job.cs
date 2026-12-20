using System;
using System.Collections.Generic;
using System.Linq;

namespace PcShop.Core.Jobs;

/// <summary>Where the ticket is (R1, R10).</summary>
public enum JobState
{
    /// <summary>Shown on the ticket panel, not yet accepted: no machine on the bench.</summary>
    Offered,

    /// <summary>Accepted: the machine is on the bench.</summary>
    Accepted,

    /// <summary>Handed back and paid: the ticket is closed for good.</summary>
    Closed,
}

/// <summary>
/// The one job: Offered, Accepted, Closed. It carries its own list of success criteria; every press of Hand back judges all of them
/// afresh, and the job pays only when every one is met.
/// </summary>
public sealed class Job
{
    private bool[] _met;
    private bool _wasChecked;

    /// <summary>A job that pays <paramref name="pay"/> pounds and asks <paramref name="criteria"/> of the machine (at least one).</summary>
    public Job(int pay, IReadOnlyList<SuccessCriterion> criteria)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pay);
        ArgumentNullException.ThrowIfNull(criteria);
        if (criteria.Count == 0)
        {
            throw new ArgumentException("a job needs at least one criterion", nameof(criteria));
        }

        Pay = pay;
        Criteria = [.. criteria];
        _met = new bool[Criteria.Count];
    }

    /// <summary>Raised after <see cref="State"/> changes.</summary>
    public event Action? Changed;

    /// <summary>Raised after every press of Hand back that checked the list, paid or not, once <see cref="MetAtLastCheck"/> is new.</summary>
    public event Action? HandBackChecked;

    /// <summary>What the job pays in pounds, from the data.</summary>
    public int Pay { get; }

    /// <summary>What the job asks of the machine, in the order of the data.</summary>
    public IReadOnlyList<SuccessCriterion> Criteria { get; }

    /// <summary>For each criterion, in list order, whether the last press of Hand back found it met. All false before any press.</summary>
    public IReadOnlyList<bool> MetAtLastCheck => _met;

    /// <summary>The ticket's marks, in the order of <see cref="Criteria"/>: all unchecked before the first press of Hand back, then a tick or a cross for every one.</summary>
    public IReadOnlyList<CriterionMark> Marks =>
        [.. _met.Select(met => !_wasChecked ? CriterionMark.NotChecked : met ? CriterionMark.Met : CriterionMark.NotMet)];

    /// <summary>Where the ticket is.</summary>
    public JobState State { get; private set; }

    /// <summary>Accepts the offered job; false (and nothing changes) when it was not on offer.</summary>
    public bool Accept()
    {
        if (State != JobState.Offered)
        {
            return false;
        }

        State = JobState.Accepted;
        Changed?.Invoke();
        return true;
    }

    /// <summary>
    /// Hands the machine back, as <paramref name="facts"/> describe it now, and pays into <paramref name="wallet"/>. Every criterion is judged afresh
    /// from <paramref name="facts"/>; nothing from an earlier press counts. When all are met the job pays and closes. Otherwise the money and the ticket
    /// are unchanged and the result says what kind of thing is wrong (<see cref="HandBackProblem"/>). A job that is not open
    /// (<see cref="HandBackOutcome.NoOpenJob"/>, which also stops a second hand back) checks nothing.
    /// </summary>
    public HandBackResult TryHandBack(HandBackFacts facts, Wallet wallet)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(wallet);
        if (State != JobState.Accepted)
        {
            return HandBackResult.NoOpenJob;
        }

        _wasChecked = true;
        _met = [.. Criteria.Select(criterion => facts.Meets(criterion.Check))];
        var problems = Criteria.Where((_, index) => !_met[index]).Select(criterion => criterion.Check.Problem()).ToList();
        var isDone = problems.Count == 0;
        if (isDone)
        {
            wallet.Add(Pay);
            State = JobState.Closed;
        }

        HandBackChecked?.Invoke();
        if (isDone)
        {
            Changed?.Invoke();
            return HandBackResult.Paid;
        }

        return HandBackResult.NotDone(problems.Contains(HandBackProblem.NotWorking) ? HandBackProblem.NotWorking : HandBackProblem.LeftUndone);
    }
}
