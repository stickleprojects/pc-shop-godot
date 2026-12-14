using System;

namespace PcShop.Core;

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

/// <summary>The one job: Offered, Accepted, Closed. Handing back needs a machine that has really booted since its last change (R11 a).</summary>
public sealed class Job
{
    /// <summary>A job that pays <paramref name="pay"/> pounds.</summary>
    public Job(int pay)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pay);
        Pay = pay;
    }

    /// <summary>Raised after <see cref="State"/> changes.</summary>
    public event Action? Changed;

    /// <summary>What the job pays in pounds, from the data.</summary>
    public int Pay { get; }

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
    /// Hands the machine back and pays into <paramref name="wallet"/>. Refuses, with the money and the ticket unchanged,
    /// when the job is not open (<see cref="Refusal.NoOpenJob"/>, which also stops a second hand-back) or when the machine
    /// has not booted since its last change (<see cref="Refusal.DoesNotBoot"/>).
    /// </summary>
    public Refusal? TryHandBack(Machine machine, Wallet wallet)
    {
        ArgumentNullException.ThrowIfNull(machine);
        ArgumentNullException.ThrowIfNull(wallet);
        if (State != JobState.Accepted)
        {
            return Refusal.NoOpenJob;
        }

        if (!machine.BootedSinceChange)
        {
            return Refusal.DoesNotBoot;
        }

        wallet.Add(Pay);
        State = JobState.Closed;
        Changed?.Invoke();
        return null;
    }
}
