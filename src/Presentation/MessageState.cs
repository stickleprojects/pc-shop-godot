using System;
using PcShop.Domain.Chassis;

namespace PcShop.Presentation;

/// <summary>The message line's state (R11): the reason for the last refusal, shown for a few seconds and then gone.</summary>
public sealed class MessageState
{
    /// <summary>How long a message stays: long enough to read one short sentence.</summary>
    public const double ShowSeconds = 3;

    private double _left;

    /// <summary>Raised after <see cref="Text"/> changes.</summary>
    public event Action? Changed;

    /// <summary>What the line says now; empty when nothing is shown.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>True while a message is shown.</summary>
    public bool IsShown => _left > 0;

    /// <summary>Shows <paramref name="refusal"/>'s reason, replacing any message already there.</summary>
    public void Show(Refusal refusal) => Show(refusal.Reason());

    /// <summary>Shows <paramref name="text"/> for <see cref="ShowSeconds"/>, replacing any message already there.</summary>
    public void Show(string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        Text = text;
        _left = ShowSeconds;
        Changed?.Invoke();
    }

    /// <summary>Takes the message away at once; nothing changes when none is shown.</summary>
    public void Clear()
    {
        if (!IsShown)
        {
            return;
        }

        _left = 0;
        Text = string.Empty;
        Changed?.Invoke();
    }

    /// <summary>Lets <paramref name="seconds"/> pass; the message goes when its time is up.</summary>
    public void Tick(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (!IsShown)
        {
            return;
        }

        _left -= seconds;
        if (!IsShown)
        {
            Text = string.Empty;
            Changed?.Invoke();
        }
    }
}
