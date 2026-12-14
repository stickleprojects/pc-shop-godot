using System;
using System.Collections.Generic;
using System.Globalization;

namespace PcShop.Core;

/// <summary>The POST screen's text and timing (R9), all from the data.</summary>
/// <param name="MemoryKb">The memory count the screen counts up to, in kilobytes.</param>
/// <param name="CountSeconds">How long the count takes.</param>
/// <param name="LineSeconds">How long between one following line appearing and the next, and before the prompt.</param>
/// <param name="MemoryLine">The count's line, with <see cref="PostScreen.KbPlaceholder"/> where the number goes.</param>
/// <param name="Lines">The lines shown once the count is done, one after another.</param>
/// <param name="Prompt">The last line, once everything else is up.</param>
public sealed record PostScript(
    int MemoryKb,
    double CountSeconds,
    double LineSeconds,
    string MemoryLine,
    IReadOnlyList<string> Lines,
    string Prompt);

/// <summary>What the monitor shows <c>t</c> seconds after a good boot: the memory count rising, then the lines, then the prompt.</summary>
public sealed class PostScreen
{
    /// <summary>Where the count's number goes in <see cref="PostScript.MemoryLine"/>.</summary>
    public const string KbPlaceholder = "{kb}";

    private readonly PostScript _script;

    /// <summary>A screen that plays <paramref name="script"/>; its memory count and both durations must be more than 0.</summary>
    public PostScreen(PostScript script)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(script.MemoryKb);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(script.CountSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(script.LineSeconds);
        _script = script;
    }

    /// <summary>The lines on screen at <paramref name="seconds"/> after the machine booted: none before it, then only the count while it runs.</summary>
    public IReadOnlyList<string> LinesAt(double seconds)
    {
        if (!(seconds >= 0))
        {
            return [];
        }

        var counted = (int)Math.Min(_script.MemoryKb, _script.MemoryKb * seconds / _script.CountSeconds);
        var lines = new List<string> { _script.MemoryLine.Replace(KbPlaceholder, counted.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal) };
        if (seconds < _script.CountSeconds)
        {
            return lines;
        }

        var after = seconds - _script.CountSeconds;
        for (var i = 0; i < _script.Lines.Count && after >= (i + 1) * _script.LineSeconds; i++)
        {
            lines.Add(_script.Lines[i]);
        }

        if (after >= (_script.Lines.Count + 1) * _script.LineSeconds)
        {
            lines.Add(_script.Prompt);
        }

        return lines;
    }

    /// <summary>The text the monitor shows <paramref name="seconds"/> after a good boot: <see cref="LinesAt"/> one to a line.</summary>
    public string TextAt(double seconds) => string.Join('\n', LinesAt(seconds));
}
