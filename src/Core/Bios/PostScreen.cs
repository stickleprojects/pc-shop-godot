using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;

namespace PcShop.Core.Bios;

/// <summary>The POST screen's text and timing (R9), all from the data.</summary>
/// <param name="MemoryKb">The memory count the screen counts up to, in kilobytes.</param>
/// <param name="CountSeconds">How long the count takes.</param>
/// <param name="LineSeconds">How long between one following line appearing and the next, and before the prompt.</param>
/// <param name="MemoryLine">The count's line, with <see cref="PostScreen.KbPlaceholder"/> where the number goes.</param>
/// <param name="Lines">The lines shown once the count is done, one after another, with a line for each drive already filled in.</param>
/// <param name="Prompt">The last line, once everything else is up.</param>
/// <param name="DiskLineIndex">Where the first drive's line is in <paramref name="Lines"/>, or null when the script has no drive line (the hard disk LED then never lights).</param>
/// <param name="ControllerLineIndex">Where the drive controller card's line is in <paramref name="Lines"/>, or null when the script has none; the screen leaves it out while the machine has no controller card (R12).</param>
/// <param name="LineOwners">The drive each line is the line of, by its hidden id, one entry for each of <paramref name="Lines"/> (null for a line that is no drive's); the screen leaves a drive's line out while that drive is not fitted (R12). Null means no line has an owner.</param>
/// <param name="DiskLineCount">How many hard disk lines there are, from <paramref name="DiskLineIndex"/> on.</param>
/// <param name="DriveLines">Each drive's line in <paramref name="Lines"/>, with the line it shows instead when the machine does not find the drive (change 0038); none for a script made without them.</param>
public sealed record PostScript(
    int MemoryKb,
    double CountSeconds,
    double LineSeconds,
    string MemoryLine,
    IReadOnlyList<string> Lines,
    string Prompt,
    int? DiskLineIndex = null,
    int? ControllerLineIndex = null,
    IReadOnlyList<UnitId?>? LineOwners = null,
    int DiskLineCount = 0,
    IReadOnlyList<DriveLine>? DriveLines = null)
{
    /// <summary>
    /// The script for the machine as it is now (change 0038): each drive that is fitted and that the machine does not find (<see cref="HardDisk.IsFound"/>, <see cref="FloppyDrive.IsFound"/>) has its own
    /// line say so, and every other line is as it was. <paramref name="disks"/> and <paramref name="floppies"/> are the drives the machine has now; a drive that is not among them has no line shown (R12), so none is changed.
    /// </summary>
    public PostScript For(IReadOnlyList<HardDisk> disks, IReadOnlyList<FloppyDrive> floppies)
    {
        ArgumentNullException.ThrowIfNull(disks);
        ArgumentNullException.ThrowIfNull(floppies);
        var lines = Lines.ToList();
        foreach (var drive in DriveLines ?? [])
        {
            var found = drive.IsFloppy ? floppies.FirstOrDefault(candidate => candidate.Unit == drive.Owner)?.IsFound : disks.FirstOrDefault(candidate => candidate.Unit == drive.Owner)?.IsFound;
            if (found == false)
            {
                lines[drive.Index] = drive.NotFound;
            }
        }

        return this with { Lines = lines };
    }
}

/// <summary>One drive's line of the POST screen, and the line that replaces it when the machine does not find the drive.</summary>
/// <param name="Index">Where the drive's line is in the script's lines.</param>
/// <param name="IsFloppy">True for a floppy drive, false for a hard disk.</param>
/// <param name="Owner">The drive's hidden id: the drive the line belongs to, wherever it is in the machine's list.</param>
/// <param name="NotFound">The line shown when the machine does not find the drive.</param>
public sealed record DriveLine(int Index, bool IsFloppy, UnitId Owner, string NotFound);

/// <summary>What the monitor shows <c>t</c> seconds after a good boot: the memory count rising, then the lines, then the prompt.</summary>
public sealed class PostScreen
{
    /// <summary>Where the count's number goes in <see cref="PostScript.MemoryLine"/>.</summary>
    public const string KbPlaceholder = "{kb}";

    /// <summary>Where a drive's number goes in the disk line: 0 for the first drive.</summary>
    public const string DiskPlaceholder = "{disk}";

    /// <summary>Where a drive's size goes in the disk line, in megabytes.</summary>
    public const string MegabytesPlaceholder = "{mb}";

    /// <summary>Where a floppy drive's number goes in the floppy line: 0 for the first drive.</summary>
    public const string FloppyPlaceholder = "{floppy}";

    /// <summary>Where a floppy drive's size goes in the floppy line, in kilobytes.</summary>
    public const string FloppyKilobytesPlaceholder = "{floppyKb}";

    /// <summary>The disk line shown for a hard disk the machine does not find, when the data gives none.</summary>
    public const string DefaultDiskNotFound = "Fixed disk {disk} ... not found";

    /// <summary>The floppy line shown for a floppy drive the machine does not find, when the data gives none.</summary>
    public const string DefaultFloppyNotFound = "Floppy drive {floppy} ... not found";

    /// <summary>How long the hard disk LED stays lit, then dark, while the machine reads the disk, in seconds.</summary>
    public const double DiskFlickerSeconds = 0.1;

    // One lit and one dark spell make a full flicker; the LED is lit in the first of each pair.
    private const int LitAndDark = 2;

    // The count's line and the prompt, which come either side of the script's own lines.
    private const int RowsBesidesLines = 2;

    private readonly PostScript _script;
    private readonly Func<bool> _hasController;
    private readonly Func<UnitId, bool> _isFitted;

    /// <summary>
    /// A screen that plays <paramref name="script"/>; its memory count and both durations must be more than 0. <paramref name="hasController"/> says, each time the screen is
    /// read, whether the machine has its drive controller card: without it the controller's line is not shown and the other lines come up unchanged (R12). Null means it has.
    /// <paramref name="isFitted"/> says, the same way, whether the drive with an id is fitted: a drive's line is not shown while it is not (R12). Null means every drive is.
    /// </summary>
    public PostScreen(PostScript script, Func<bool>? hasController = null, Func<UnitId, bool>? isFitted = null)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentOutOfRangeException.ThrowIfNegative(script.MemoryKb);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(script.CountSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(script.LineSeconds);
        _script = script;
        _hasController = hasController ?? (() => true);
        _isFitted = isFitted ?? (_ => true);
    }

    // The script's lines as the machine has them now: the controller's line only while the machine has the card, a drive's only while it is fitted.
    private IReadOnlyList<string> Lines => [.. _script.Lines.Where((_, at) => Shown(at))];

    private bool Shown(int at) =>
        (at != _script.ControllerLineIndex || _hasController()) && (_script.LineOwners?[at] is not { } owner || _isFitted(owner));

    // Where the first hard disk's line is now, counting only the lines shown; null while no hard disk's line is.
    private int? DiskLine
    {
        get
        {
            if (_script.DiskLineIndex is not { } first)
            {
                return null;
            }

            var shownBefore = 0;
            for (var at = 0; at < first + Math.Max(1, _script.DiskLineCount); at++)
            {
                if (!Shown(at))
                {
                    continue;
                }

                if (at >= first)
                {
                    return shownBefore;
                }

                shownBefore++;
            }

            return null;
        }
    }

    /// <summary>True when <paramref name="line"/> is the data's disk line: it holds both <see cref="DiskPlaceholder"/> and <see cref="MegabytesPlaceholder"/>.</summary>
    public static bool IsDiskLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return line.Contains(DiskPlaceholder, StringComparison.Ordinal) && line.Contains(MegabytesPlaceholder, StringComparison.Ordinal);
    }

    /// <summary>True when <paramref name="line"/> is the data's floppy line: it holds both <see cref="FloppyPlaceholder"/> and <see cref="FloppyKilobytesPlaceholder"/>.</summary>
    public static bool IsFloppyLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return line.Contains(FloppyPlaceholder, StringComparison.Ordinal) && line.Contains(FloppyKilobytesPlaceholder, StringComparison.Ordinal);
    }

    /// <summary>The floppy line filled in for the floppy drive at <paramref name="index"/> in the machine's list of floppy drives.</summary>
    public static string FloppyLine(string floppyLine, int index, FloppyDrive drive)
    {
        ArgumentNullException.ThrowIfNull(floppyLine);
        ArgumentNullException.ThrowIfNull(drive);
        return floppyLine
            .Replace(FloppyPlaceholder, index.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace(FloppyKilobytesPlaceholder, drive.Kilobytes.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    /// <summary>The not-found line of a hard disk, with its number put in; <paramref name="notFoundLine"/> holds <see cref="DiskPlaceholder"/>.</summary>
    public static string DiskNotFoundLine(string notFoundLine, int index)
    {
        ArgumentNullException.ThrowIfNull(notFoundLine);
        return notFoundLine.Replace(DiskPlaceholder, index.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    /// <summary>The not-found line of a floppy drive, with its number put in; <paramref name="notFoundLine"/> holds <see cref="FloppyPlaceholder"/>.</summary>
    public static string FloppyNotFoundLine(string notFoundLine, int index)
    {
        ArgumentNullException.ThrowIfNull(notFoundLine);
        return notFoundLine.Replace(FloppyPlaceholder, index.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    /// <summary>The disk line filled in for the drive at <paramref name="index"/> in the machine's drive list.</summary>
    public static string DriveLine(string diskLine, int index, HardDisk drive)
    {
        ArgumentNullException.ThrowIfNull(diskLine);
        ArgumentNullException.ThrowIfNull(drive);
        return diskLine
            .Replace(DiskPlaceholder, index.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace(MegabytesPlaceholder, drive.Megabytes.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    /// <summary>How many rows the whole screen needs: the count's line, each following line and the prompt.</summary>
    public int Rows => Lines.Count + RowsBesidesLines;

    /// <summary>How many characters wide the widest line is, with the count at its end, so a screen can be made to fit it.</summary>
    public int Columns => Lines
        .Append(_script.MemoryLine.Replace(KbPlaceholder, _script.MemoryKb.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal))
        .Append(_script.Prompt)
        .Max(line => line.Length);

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
        var script = Lines;
        for (var i = 0; i < script.Count && after >= (i + 1) * _script.LineSeconds; i++)
        {
            lines.Add(script[i]);
        }

        if (after >= (script.Count + 1) * _script.LineSeconds)
        {
            lines.Add(_script.Prompt);
        }

        return lines;
    }

    /// <summary>
    /// True when the hard disk LED is lit <paramref name="seconds"/> after a good boot: it flickers from the moment the first drive's line appears
    /// until the prompt appears (lit first, then <see cref="DiskFlickerSeconds"/> each way), and is dark before and after.
    /// </summary>
    public bool DiskLedLitAt(double seconds)
    {
        if (DiskLine is not { } line || !(seconds >= 0))
        {
            return false;
        }

        var start = _script.CountSeconds + ((line + 1) * _script.LineSeconds);
        var end = _script.CountSeconds + ((Lines.Count + 1) * _script.LineSeconds);
        return seconds >= start && seconds < end && (long)((seconds - start) / DiskFlickerSeconds) % LitAndDark == 0;
    }

    /// <summary>The text the monitor shows <paramref name="seconds"/> after a good boot: <see cref="LinesAt"/> one to a line.</summary>
    public string TextAt(double seconds) => string.Join('\n', LinesAt(seconds));
}
