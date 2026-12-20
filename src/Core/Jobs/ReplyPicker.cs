using System;
using System.Collections.Generic;

namespace PcShop.Core.Jobs;

/// <summary>Picks what the customer says when a job is handed back unfinished: one of the data's replies at random, never the same one twice running while there is another.</summary>
public sealed class ReplyPicker
{
    private readonly IReadOnlyList<string> _replies;
    private readonly Random _random;
    private int? _last;

    /// <summary>A picker over <paramref name="replies"/> (at least one), drawing from <paramref name="random"/>.</summary>
    public ReplyPicker(IReadOnlyList<string> replies, Random random)
    {
        ArgumentNullException.ThrowIfNull(replies);
        ArgumentNullException.ThrowIfNull(random);
        if (replies.Count == 0)
        {
            throw new ArgumentException("there must be at least one reply", nameof(replies));
        }

        _replies = [.. replies];
        _random = random;
    }

    /// <summary>The next reply.</summary>
    public string Next()
    {
        if (_last is { } last && _replies.Count > 1)
        {
            // one fewer to choose from, and every choice from the last reply on moves up by one, so each other reply is equally likely
            var choice = _random.Next(_replies.Count - 1);
            _last = choice >= last ? choice + 1 : choice;
        }
        else
        {
            _last = _random.Next(_replies.Count);
        }

        return _replies[_last.Value];
    }
}
